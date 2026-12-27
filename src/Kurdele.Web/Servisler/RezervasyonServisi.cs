using System.Data;
using Kurdele.Web.Altyapi;
using Kurdele.Web.Modeller;
using Kurdele.Web.Veri;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Kurdele.Web.Servisler;

/// <summary>
/// Talep → teklif → kapora → düğün → tamamlandı yolculuğunun bütün kuralları burada.
/// Controller'lar yalnız formu okur ve bu servisi çağırır.
/// </summary>
public class RezervasyonServisi(KurdeleDb db, TakvimServisi takvim, BildirimServisi bildirim, TimeProvider saat)
{
    private DateOnly Bugun => saat.Bugun();

    // ---------- Talep ve teklif ----------

    public async Task<(Salon Salon, Paket Paket, List<Ekstra> Ekstralar, List<RezervasyonKalemi> Kalemler)> Hesapla(
        int salonId, int paketId, int[] ekstraIdler, int kisi, DateOnly tarih)
    {
        var salon = await db.Salonlar.Include(s => s.Paketler).Include(s => s.Ekstralar).AsSplitQuery()
            .FirstOrDefaultAsync(s => s.Id == salonId) ?? throw new KuralHatasi("Salon bulunamadı.");
        var paket = salon.Paketler.FirstOrDefault(p => p.Id == paketId && p.Aktif)
            ?? throw new KuralHatasi("Bir paket seç.");
        var ekstralar = salon.Ekstralar.Where(e => e.Aktif && ekstraIdler.Contains(e.Id)).ToList();
        if (kisi < salon.EnAzKisi || kisi > salon.Kapasite)
            throw new KuralHatasi($"Bu salon {salon.EnAzKisi} ile {salon.Kapasite} kişi arasındaki davetleri alıyor.");
        return (salon, paket, ekstralar, FiyatHesabi.Kalemler(salon, paket, ekstralar, kisi, tarih));
    }

    public async Task<Talep> TalepAc(int ciftId, int salonId, Organizasyon tur, DateOnly tarih, Seans seans,
        int kisi, int paketId, int[] ekstralar, string not)
    {
        TarihUygunMu(tarih);
        var h = await Hesapla(salonId, paketId, ekstralar, kisi, tarih);
        if (h.Salon.Durum != SalonDurumu.Yayinda) throw new KuralHatasi("Bu salon şu an teklif almıyor.");
        if (!await takvim.BosMu(salonId, tarih, seans)) throw new KuralHatasi("Bu tarih ve seans dolu. Takvimden boş bir gün seç.");
        if (await db.Talepler.AnyAsync(t => t.CiftId == ciftId && t.SalonId == salonId && t.Tarih == tarih && t.Seans == seans
                && (t.Durum == TalepDurumu.Bekliyor || t.Durum == TalepDurumu.TeklifVerildi)))
            throw new KuralHatasi("Bu tarih için zaten açık bir talebin var. Taleplerim sayfasından takip edebilirsin.");

        var talep = new Talep
        {
            CiftId = ciftId, SalonId = salonId, Tur = tur, Tarih = tarih, Seans = seans, KisiSayisi = kisi, PaketId = paketId,
            EkstraIdler = string.Join(',', h.Ekstralar.Select(e => e.Id)), Not = not.Trim(),
            TahminiTutar = h.Kalemler.Sum(k => k.Tutar), Olusturuldu = saat.Simdi()
        };
        db.Talepler.Add(talep);
        bildirim.Ekle(h.Salon.SahipId, $"Yeni teklif isteği: {tarih.Orta()} {seans.Yazi().ToLower(Uzantilar.Tr)}, {kisi} kişi.", "/panel/talepler");
        await db.SaveChangesAsync();
        return talep;
    }

    public async Task TeklifVer(int salonId, int talepId, decimal tutar, string not, int gecerlilikGun)
    {
        var t = await db.Talepler.Include(x => x.Salon).FirstOrDefaultAsync(x => x.Id == talepId && x.SalonId == salonId)
            ?? throw new KuralHatasi("Talep bulunamadı.");
        if (t.Durum is not (TalepDurumu.Bekliyor or TalepDurumu.TeklifVerildi)) throw new KuralHatasi("Bu talep artık açık değil.");
        if (tutar <= 0) throw new KuralHatasi("Teklif tutarı sıfırdan büyük olmalı.");
        if (gecerlilikGun is < 1 or > 60) throw new KuralHatasi("Teklif 1 ile 60 gün arasında geçerli olabilir.");
        if (t.Tarih <= Bugun) throw new KuralHatasi("Talebin tarihi geçmiş.");
        if (!await takvim.BosMu(salonId, t.Tarih, t.Seans)) throw new KuralHatasi("Bu tarih takvimde dolu; önce tarihi boşalt ya da talebi reddet.");

        t.Durum = TalepDurumu.TeklifVerildi;
        t.TeklifTutari = tutar;
        t.TeklifNotu = not.Trim();
        var son = Bugun.AddDays(gecerlilikGun);
        t.TeklifGecerlilik = son < t.Tarih ? son : t.Tarih.AddDays(-1);
        bildirim.Ekle(t.CiftId, $"{t.Salon!.Ad} teklif verdi: {tutar.Lira()}.", $"/taleplerim#talep-{t.Id}");
        await db.SaveChangesAsync();
    }

    public async Task TalepReddet(int salonId, int talepId, string neden)
    {
        var t = await db.Talepler.Include(x => x.Salon).FirstOrDefaultAsync(x => x.Id == talepId && x.SalonId == salonId)
            ?? throw new KuralHatasi("Talep bulunamadı.");
        if (t.Durum is not (TalepDurumu.Bekliyor or TalepDurumu.TeklifVerildi)) throw new KuralHatasi("Bu talep artık açık değil.");
        t.Durum = TalepDurumu.Reddedildi;
        t.TeklifNotu = neden.Trim();
        bildirim.Ekle(t.CiftId, $"{t.Salon!.Ad} {t.Tarih.Orta()} talebine olumsuz döndü.", $"/taleplerim#talep-{t.Id}");
        await db.SaveChangesAsync();
    }

    public async Task Vazgec(int ciftId, int talepId)
    {
        var t = await db.Talepler.Include(x => x.Salon).FirstOrDefaultAsync(x => x.Id == talepId && x.CiftId == ciftId)
            ?? throw new KuralHatasi("Talep bulunamadı.");
        if (t.Durum is not (TalepDurumu.Bekliyor or TalepDurumu.TeklifVerildi)) throw new KuralHatasi("Bu talep artık açık değil.");
        t.Durum = TalepDurumu.Vazgecildi;
        bildirim.Ekle(t.Salon!.SahipId, $"{t.Tarih.Orta()} talebinden vazgeçildi.", "/panel/talepler");
        await db.SaveChangesAsync();
    }

    public async Task<Rezervasyon> TeklifiKabulEt(int ciftId, int talepId, string birinci, string ikinci)
    {
        var t = await db.Talepler.Include(x => x.Salon).Include(x => x.Cift).FirstOrDefaultAsync(x => x.Id == talepId && x.CiftId == ciftId)
            ?? throw new KuralHatasi("Teklif bulunamadı.");
        if (t.Durum != TalepDurumu.TeklifVerildi) throw new KuralHatasi("Bu talepte kabul edilecek bir teklif yok.");
        if (t.TeklifGecerlilik < Bugun) throw new KuralHatasi("Teklifin süresi dolmuş. Salondan yenilemesini iste.");
        if (string.IsNullOrWhiteSpace(birinci) || string.IsNullOrWhiteSpace(ikinci)) throw new KuralHatasi("Sözleşme için iki adı da yaz.");

        // Paket sonradan kapatılmış olabilir; teklif verildiyse yine de geçerlidir.
        var paket = await db.Paketler.FirstAsync(p => p.Id == t.PaketId);
        var ekstralar = await db.Ekstralar.Where(e => t.EkstraDizisi.Contains(e.Id)).ToListAsync();
        var kalemler = FiyatHesabi.TutaraEsitle(
            FiyatHesabi.Kalemler(t.Salon!, paket, ekstralar, t.KisiSayisi, t.Tarih), t.TeklifTutari!.Value);

        var r = new Rezervasyon
        {
            SalonId = t.SalonId, CiftId = ciftId, BirinciAd = birinci.Trim(), IkinciAd = ikinci.Trim(),
            Telefon = t.Cift!.Telefon, Eposta = t.Cift.Eposta, Tur = t.Tur, Tarih = t.Tarih, Seans = t.Seans,
            KisiSayisi = t.KisiSayisi, PaketAdi = paket.Ad, PaketIcerigi = paket.Icerik, Kalemler = kalemler
        };
        await using var islem = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        await Yerlestir(r, t.Salon!);
        t.Durum = TalepDurumu.KabulEdildi;
        t.RezervasyonId = r.Id;
        bildirim.Ekle(t.Salon!.SahipId, $"{r.Isimler} teklifi kabul etti. {r.OpsiyonSon!.Value.Orta()} gününe kadar kapora bekleniyor.", $"/dugun/{r.Id}");
        await db.SaveChangesAsync();
        await islem.CommitAsync();
        return r;
    }

    /// <summary>Kapıdan ya da telefonla gelen müşteri için salonun açtığı kayıt.</summary>
    public async Task<Rezervasyon> ElleAc(int salonId, Rezervasyon r, int paketId, int[] ekstraIdler, decimal? anlasilanTutar)
    {
        TarihUygunMu(r.Tarih);
        if (string.IsNullOrWhiteSpace(r.BirinciAd)) throw new KuralHatasi("Müşterinin adını yaz.");
        var h = await Hesapla(salonId, paketId, ekstraIdler, r.KisiSayisi, r.Tarih);
        if (anlasilanTutar <= 0) throw new KuralHatasi("Anlaşılan tutar sıfırdan büyük olmalı.");
        r.SalonId = salonId;
        r.PaketAdi = h.Paket.Ad;
        r.PaketIcerigi = h.Paket.Icerik;
        r.Kalemler = anlasilanTutar is { } son ? FiyatHesabi.TutaraEsitle(h.Kalemler, son) : h.Kalemler;
        await using var islem = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        await Yerlestir(r, h.Salon);
        await islem.CommitAsync();
        return r;
    }

    private async Task Yerlestir(Rezervasyon r, Salon salon)
    {
        if (!await takvim.BosMu(salon.Id, r.Tarih, r.Seans)) throw new KuralHatasi("Bu tarih ve seans az önce doldu.");
        var kaporaSon = Bugun.AddDays(salon.OpsiyonGun);
        if (kaporaSon >= r.Tarih) kaporaSon = r.Tarih.AddDays(-1);
        r.Toplam = r.Kalemler.Sum(k => k.Tutar);
        r.KesintiYuzdesi = salon.KesintiYuzdesi;
        r.Durum = RezervasyonDurumu.Opsiyon;
        r.OpsiyonSon = kaporaSon;
        r.Olusturuldu = saat.Simdi();
        r.Taksitler = OdemePlani.Olustur(r.Toplam, salon.KaporaYuzdesi, Bugun, kaporaSon, r.Tarih);
        r.Akis = AkisSablonu.Olustur(r.Tur, r.Seans);
        db.Rezervasyonlar.Add(r);

        // Aynı güne teklif bekleyen diğer çiftler haberdar olsun.
        var digerleri = await db.Talepler.Where(t => t.SalonId == salon.Id && t.Tarih == r.Tarih && t.Seans == r.Seans && t.CiftId != r.CiftId
            && (t.Durum == TalepDurumu.Bekliyor || t.Durum == TalepDurumu.TeklifVerildi)).ToListAsync();
        foreach (var d in digerleri)
        {
            d.Durum = TalepDurumu.TarihDoldu;
            bildirim.Ekle(d.CiftId, $"{salon.Ad} için istediğin {d.Tarih.Orta()} doldu. Başka bir gün deneyebilirsin.", $"/salon/{salon.Slug}#takvim");
        }
        await BenzersizKaydet();
    }

    // ---------- Para ----------

    /// <summary>Ödemeyi kasaya işler. Kapora tamamlandıysa tarih kesinleşir ve true döner (takvime altın takılır).</summary>
    public async Task<bool> OdemeAl(int salonId, int rezervasyonId, decimal tutar, OdemeYontemi yontem, DateOnly tarih, string aciklama)
    {
        // Yazma kilidi okumadan önce alınır: aynı anda iki ödeme girilse bile kalan borç aşılmaz.
        await using var islem = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var r = await Getir(salonId, rezervasyonId);
        if (!r.Gecerli) throw new KuralHatasi("Bu rezervasyon açık değil, ödeme alınamaz.");
        if (tutar <= 0) throw new KuralHatasi("Tutar sıfırdan büyük olmalı.");
        if (tutar > r.Kalan) throw new KuralHatasi($"Kalan borç {r.Kalan.Lira()}. Bundan fazlası alınamaz.");
        if (tarih > Bugun) throw new KuralHatasi("Ödeme tarihi ileri bir gün olamaz.");

        r.Hareketler.Add(new()
        {
            SalonId = salonId, Tur = HareketTuru.Gelir, Kategori = "Düğün ödemesi",
            Tutar = tutar, Yontem = yontem, Tarih = tarih, Aciklama = aciklama.Trim()
        });
        var kesinlesti = false;
        if (r.Durum == RezervasyonDurumu.Opsiyon && r.Odenen >= r.Taksitler.OrderBy(t => t.Sira).First().Tutar)
        {
            r.Durum = RezervasyonDurumu.Kesin;
            r.OpsiyonSon = null;
            kesinlesti = true;
            await KesintiyiKaldir(r);
        }
        bildirim.Ekle(r.CiftId, kesinlesti
            ? $"Kapora alındı, {r.Tarih.Orta()} artık sizin!"
            : $"{tutar.Lira()} ödemen işlendi. Kalan: {r.Kalan.Lira()}.", $"/dugun/{r.Id}");
        await db.SaveChangesAsync();
        await islem.CommitAsync();
        return kesinlesti;
    }

    /// <summary>Sözleşme sözü: iptal edilen gün başkasına satıldıysa eski müşteriden kesinti alınmaz.</summary>
    private async Task KesintiyiKaldir(Rezervasyon yeni)
    {
        var eskiler = await db.Rezervasyonlar.Where(x => x.SalonId == yeni.SalonId && x.Tarih == yeni.Tarih && x.Seans == yeni.Seans
            && x.Durum == RezervasyonDurumu.Iptal && x.IptalKesintisi > 0).ToListAsync();
        foreach (var e in eskiler)
        {
            var metin = $"{e.Tarih.Orta()} yeniden satıldı: {e.Isimler} için yapılan {e.IptalKesintisi.Lira()} kesinti kalktı, iade edilecek.";
            e.IptalKesintisi = 0;
            bildirim.Ekle(yeni.Salon!.SahipId, metin, $"/dugun/{e.Id}");
            bildirim.Ekle(e.CiftId, metin, $"/dugun/{e.Id}");
        }
    }

    /// <summary>Yanlış girilen ödemeyi siler. Kapora eksik kalırsa kayıt yeniden kapora bekler.</summary>
    public async Task HareketSil(int salonId, int hareketId)
    {
        await using var islem = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var h = await db.Hareketler.FirstOrDefaultAsync(x => x.Id == hareketId && x.SalonId == salonId)
            ?? throw new KuralHatasi("Kayıt bulunamadı.");
        if (h.RezervasyonId is { } rid)
        {
            var r = await Getir(salonId, rid);
            if (h.Tur == HareketTuru.Gelir && r.Durum is RezervasyonDurumu.Tamamlandi or RezervasyonDurumu.Iptal)
                throw new KuralHatasi("Kapanmış bir düğünün ödemesi silinemez.");
            if (h.Kategori == "Personel yevmiyesi")
                throw new KuralHatasi("Yevmiye ödemesi düğünün Ekip sayfasından geri alınır.");
            r.Hareketler.Remove(h);
            if (r.Durum == RezervasyonDurumu.Kesin && r.Odenen < r.Taksitler.OrderBy(t => t.Sira).First().Tutar)
            {
                r.Durum = RezervasyonDurumu.Opsiyon;
                var son = Bugun.AddDays(r.Salon!.OpsiyonGun);
                r.OpsiyonSon = son < r.Tarih ? son : r.Tarih;
            }
        }
        db.Hareketler.Remove(h);
        await db.SaveChangesAsync();
        await islem.CommitAsync();
    }

    public async Task IadeKaydet(int salonId, int rezervasyonId, OdemeYontemi yontem)
    {
        await using var islem = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var r = await Getir(salonId, rezervasyonId);
        var tutar = r.IadeEdilecek;
        if (tutar <= 0) throw new KuralHatasi("İade edilecek tutar yok.");
        r.Hareketler.Add(new()
        {
            SalonId = salonId, Tur = HareketTuru.Iade, Kategori = "İptal iadesi", Tutar = tutar,
            Yontem = yontem, Tarih = Bugun, Aciklama = $"{r.Isimler}, {r.Tarih.Orta()}"
        });
        bildirim.Ekle(r.CiftId, $"{r.Salon!.Ad} {tutar.Lira()} iadeni kaydetti.", $"/dugun/{r.Id}");
        await db.SaveChangesAsync();
        await islem.CommitAsync();
    }

    // ---------- İptal, erteleme, tamamlama ----------

    public async Task Iptal(Rezervasyon r, bool salonIptalEtti, string neden)
    {
        if (!r.Duzenlenebilir) throw new KuralHatasi("Bu rezervasyon iptal edilemez.");
        if (r.Tarih < Bugun) throw new KuralHatasi("Tarihi geçmiş bir düğün iptal edilemez.");
        r.IptalKesintisi = IptalHesabi.Kesinti(r, Bugun, salonIptalEtti);
        r.Durum = RezervasyonDurumu.Iptal;
        r.OpsiyonSon = null;
        r.IptalTarihi = Bugun;
        r.IptalNedeni = neden.Trim();
        var kime = salonIptalEtti ? r.CiftId : r.Salon!.SahipId;
        bildirim.Ekle(kime, $"{r.Isimler}, {r.Tarih.Orta()} iptal edildi." +
            (r.IadeEdilecek > 0 ? $" İade edilecek: {r.IadeEdilecek.Lira()}." : ""), $"/dugun/{r.Id}");
        await db.SaveChangesAsync();
    }

    public async Task Ertele(Rezervasyon r, DateOnly yeni, Seans seans)
    {
        if (!r.Duzenlenebilir) throw new KuralHatasi("Bu rezervasyonun tarihi değiştirilemez.");
        TarihUygunMu(yeni);
        if (yeni == r.Tarih && seans == r.Seans) throw new KuralHatasi("Yeni tarih eskisiyle aynı.");
        if (!await takvim.BosMu(r.SalonId, yeni, seans, r.Id)) throw new KuralHatasi("Yeni tarih dolu.");

        // Bitmemiş taksitler düğünle birlikte aynı gün sayısı kadar kayar.
        var kayma = yeni.DayNumber - r.Tarih.DayNumber;
        foreach (var s in OdemePlani.Dagit(r.Taksitler, r.Odenen, Bugun).Where(s => !s.Bitti && s.Taksit.Sira > 1))
        {
            var vade = s.Taksit.Vade.AddDays(kayma);
            s.Taksit.Vade = vade < Bugun ? Bugun : vade;
        }
        var eski = r.Tarih;
        r.Tarih = yeni;
        r.Seans = seans;
        if (r.OpsiyonSon >= yeni) r.OpsiyonSon = yeni.AddDays(-1);
        bildirim.Ekle(r.CiftId, $"Tarih değişti: {eski.Orta()} yerine {yeni.Orta()}, {seans.Yazi().ToLower(Uzantilar.Tr)}.", $"/dugun/{r.Id}");
        await BenzersizKaydet();
    }

    public async Task Tamamla(Rezervasyon r)
    {
        if (r.Durum != RezervasyonDurumu.Kesin) throw new KuralHatasi("Yalnız kesinleşmiş bir düğün tamamlanabilir.");
        if (r.Tarih > Bugun) throw new KuralHatasi("Düğün günü gelmeden tamamlandı denemez.");
        r.Durum = RezervasyonDurumu.Tamamlandi;
        bildirim.Ekle(r.CiftId, $"{r.Salon!.Ad} düğününüzü tamamlandı olarak işaretledi. Nasıl geçti, anlatır mısınız?", $"/dugun/{r.Id}#yorum");
        await db.SaveChangesAsync();
    }

    // ---------- Yardımcılar ----------

    private void TarihUygunMu(DateOnly tarih)
    {
        if (tarih <= Bugun) throw new KuralHatasi("Bugünden sonraki bir tarih seç.");
        if (tarih > Bugun.AddYears(3)) throw new KuralHatasi("En fazla 3 yıl sonrası için kayıt açılabilir.");
    }

    private async Task<Rezervasyon> Getir(int salonId, int id) =>
        await db.Rezervasyonlar.Include(r => r.Salon).Include(r => r.Hareketler).Include(r => r.Taksitler).AsSplitQuery()
            .FirstOrDefaultAsync(r => r.Id == id && r.SalonId == salonId) ?? throw new KuralHatasi("Rezervasyon bulunamadı.");

    private async Task BenzersizKaydet()
    {
        try { await db.SaveChangesAsync(); }
        catch (DbUpdateException e) when (e.InnerException is SqliteException { SqliteErrorCode: 19 })
        {
            throw new KuralHatasi("Bu tarih ve seans az önce doldu.");
        }
    }
}

public static class AkisSablonu
{
    public static List<AkisAdimi> Olustur(Organizasyon tur, Seans seans)
    {
        var takili = tur is Organizasyon.Dugun or Organizasyon.Nisan or Organizasyon.Sunnet;
        (int Dakika, string Baslik, string Sorumlu)[] adimlar =
        [
            (0, "Masa ve süsleme kontrolü", "Salon şefi"),
            (60, "Ses ve ışık denemesi", "Işık ve ses"),
            (120, "Davetlilerin karşılanması", "Karşılama"),
            (165, tur switch
            {
                Organizasyon.Kina => "Gelinin girişi",
                Organizasyon.Sunnet => "Sünnet çocuğunun girişi",
                Organizasyon.NikahYemegi => "Çiftin karşılanması",
                _ => "Çiftin girişi ve ilk dans"
            }, "DJ"),
            (195, "Yemek ve ikram servisi", "Salon şefi"),
            (255, tur == Organizasyon.Kina ? "Kına yakılması" : "Halay ve eğlence", "DJ"),
            (315, "Pasta kesimi", "Salon şefi"),
            (335, takili ? "Takı merasimi" : "Fotoğraf çekimi", takili ? "Karşılama" : "Fotoğrafçı"),
            (380, "Son oyunlar ve uğurlama", "Karşılama")
        ];
        var bas = seans == Seans.Gunduz ? new TimeOnly(10, 0) : new TimeOnly(17, 0);
        return adimlar.Select(a => new AkisAdimi { Saat = bas.AddMinutes(a.Dakika), Baslik = a.Baslik, Sorumlu = a.Sorumlu }).ToList();
    }
}
