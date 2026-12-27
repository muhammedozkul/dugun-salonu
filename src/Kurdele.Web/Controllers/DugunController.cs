using Kurdele.Web.Altyapi;
using Kurdele.Web.Modeller;
using Kurdele.Web.Servisler;
using Kurdele.Web.Veri;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;

namespace Kurdele.Web.Controllers;

public record DugunEkrani(Rezervasyon R, bool SalonMu, List<OdemePlani.Satir> Plan, decimal CiftKesintisi);
public record EkipEkrani(Rezervasyon R, List<Personel> Bostakiler);

/// <summary>
/// Bir düğünün dosyası: ödeme, davetli, masa, akış, ekip, sözleşme. Salon ve çift aynı sayfaları kullanır,
/// yetkisi olmayan düğmeleri görmez; kontrol ayrıca burada da yapılır.
/// </summary>
[Authorize(Roles = "Cift,Salon"), Route("dugun/{id:int}")]
public class DugunController(KurdeleDb db, RezervasyonServisi servis, TakvimServisi takvim, TimeProvider saat) : TabanController(db)
{
    private Rezervasyon R = null!;
    private bool SalonMu;

    /// <summary>Her istekten önce: kayıt bu kişinin mi? Değilse 404, varlığı bile söylenmez.</summary>
    public override async Task OnActionExecutionAsync(ActionExecutingContext c, ActionExecutionDelegate sonra)
    {
        await takvim.SuresiDolanlariKapat();
        var id = int.Parse((string)RouteData.Values["id"]!);
        var r = await Db.Rezervasyonlar.AsSplitQuery().Include(x => x.Salon!.Sahip).Include(x => x.Hareketler).Include(x => x.Taksitler)
            .Include(x => x.Kalemler).Include(x => x.Yorum).FirstOrDefaultAsync(x => x.Id == id);
        SalonMu = User.IsInRole(nameof(Rol.Salon));
        if (r == null || (SalonMu ? r.Salon!.SahipId : r.CiftId) != KullaniciId) { c.Result = NotFound(); return; }
        R = r;
        ViewBag.SalonMu = SalonMu;
        ViewBag.Rezervasyon = r;
        await sonra();
    }

    private void YalnizSalon() { if (!SalonMu) throw new KuralHatasi("Bunu yalnız salon yapabilir."); }
    private void Acik() { if (!R.Duzenlenebilir) throw new KuralHatasi("Bu düğün kapanmış, değiştirilemez."); }
    private IActionResult Don(string sayfa = "") => Redirect($"/dugun/{R.Id}{sayfa}");

    // ---------- Özet ve para ----------

    [HttpGet("")]
    public IActionResult Ozet() => View(new DugunEkrani(R, SalonMu, OdemePlani.Dagit(R.Taksitler, R.Odenen, saat.Bugun()), IptalHesabi.Kesinti(R, saat.Bugun(), false)));

    [HttpPost("odeme")]
    public async Task<IActionResult> Odeme(decimal tutar, OdemeYontemi yontem, DateOnly tarih, string aciklama = "")
    {
        YalnizSalon();
        var kesinlesti = await servis.OdemeAl(R.SalonId, R.Id, tutar, yontem, tarih, Sinirla(aciklama, 200, "Açıklama"));
        if (kesinlesti) TempData["AltinTak"] = true;
        else Bildir($"{tutar.Lira()} kasaya işlendi.");
        return Don();
    }

    [HttpPost("odeme-sil")]
    public async Task<IActionResult> OdemeSil(int hareketId)
    {
        YalnizSalon();
        if (R.Hareketler.All(h => h.Id != hareketId)) return NotFound();
        await servis.HareketSil(R.SalonId, hareketId);
        Bildir("Ödeme kaydı silindi.");
        return Don();
    }

    [HttpPost("iade")]
    public async Task<IActionResult> Iade(OdemeYontemi yontem)
    {
        YalnizSalon();
        await servis.IadeKaydet(R.SalonId, R.Id, yontem);
        Bildir("İade kasaya işlendi.");
        return Don();
    }

    [HttpPost("iptal")]
    public async Task<IActionResult> Iptal(string neden = "")
    {
        await servis.Iptal(R, SalonMu, Sinirla(neden, 500, "Neden"));
        Bildir("Rezervasyon iptal edildi, tarih yeniden boşa çıktı.");
        return Don();
    }

    [HttpPost("ertele")]
    public async Task<IActionResult> Ertele(DateOnly tarih, Seans seans)
    {
        YalnizSalon();
        await servis.Ertele(R, tarih, seans);
        Bildir($"Yeni tarih: {tarih.Uzun()}, {seans.Yazi().ToLower(Uzantilar.Tr)}.");
        return Don();
    }

    [HttpPost("tamamla")]
    public async Task<IActionResult> Tamamla()
    {
        YalnizSalon();
        await servis.Tamamla(R);
        Bildir("Düğün tamamlandı olarak işaretlendi.");
        return Don();
    }

    [HttpPost("not")]
    public async Task<IActionResult> Not(string metin = "")
    {
        YalnizSalon();
        R.SalonNotu = Sinirla(metin, 1000, "Not");
        await Db.SaveChangesAsync();
        Bildir("Not kaydedildi.");
        return Don();
    }

    [HttpPost("yorum")]
    public async Task<IActionResult> YorumYaz(int puan, string metin = "")
    {
        if (SalonMu) throw new KuralHatasi("Değerlendirmeyi çift yazar.");
        if (R.Durum != RezervasyonDurumu.Tamamlandi) throw new KuralHatasi("Değerlendirme düğünden sonra yazılır.");
        if (puan is < 1 or > 5) throw new KuralHatasi("1 ile 5 arasında bir puan seç.");
        string Ilk(string ad) => ad.Split(' ')[0];
        R.Yorum ??= new() { SalonId = R.SalonId, Yazan = R.IkinciAd == "" ? Ilk(R.BirinciAd) : $"{Ilk(R.BirinciAd)} & {Ilk(R.IkinciAd)}" };
        R.Yorum.Puan = puan;
        R.Yorum.Metin = Sinirla(metin, 1000, "Yorum");
        R.Yorum.Zaman = saat.Simdi();
        await Db.SaveChangesAsync();
        Bildir("Teşekkürler, değerlendirmen salonun sayfasında yayınlandı.");
        return Don();
    }

    // ---------- Sözleşme ----------

    [HttpGet("sozlesme")]
    public IActionResult Sozlesme() => View(R);

    [HttpPost("sozlesme")]
    public async Task<IActionResult> SozlesmeImzalandi(bool imzali)
    {
        YalnizSalon();
        Acik();
        R.SozlesmeTarihi = imzali ? saat.Bugun() : null;
        await Db.SaveChangesAsync();
        Bildir(imzali ? "Sözleşme imzalandı olarak işaretlendi." : "İmza işareti kaldırıldı.");
        return Don("/sozlesme");
    }

    // ---------- Davetliler ----------

    [HttpGet("davetliler")]
    public async Task<IActionResult> Davetliler()
    {
        await Db.Entry(R).Collection(r => r.Davetliler).Query().Include(d => d.Masa).LoadAsync();
        R.Davetliler = R.Davetliler.OrderBy(d => d.Ad, Uzantilar.TrSira).ToList();
        return View(R);
    }

    [HttpPost("davetliler")]
    public async Task<IActionResult> DavetliEkle(Taraf taraf, string liste = "")
    {
        Acik();
        var satirlar = Zorunlu(liste, 20_000, "Liste").Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (await Db.Davetliler.CountAsync(d => d.RezervasyonId == R.Id) + satirlar.Length > 1500) throw new KuralHatasi("Bir düğüne en fazla 1500 satır davetli eklenebilir.");
        foreach (var satir in satirlar)
        {
            // "Yılmaz ailesi, 4" → 4 kişi; sayı yoksa 1 kişi
            var kisi = 1;
            var ad = satir;
            var v = satir.LastIndexOf(',');
            if (v > 0 && int.TryParse(satir[(v + 1)..].Replace("kişi", "").Trim(), out var n)) { kisi = n; ad = satir[..v].Trim(); }
            if (kisi is < 1 or > 50) throw new KuralHatasi($"\"{ad}\" için kişi sayısı 1 ile 50 arasında olmalı.");
            Db.Davetliler.Add(new() { RezervasyonId = R.Id, Ad = Zorunlu(ad, 80, "Davetli adı"), KisiSayisi = kisi, Taraf = taraf });
        }
        await Db.SaveChangesAsync();
        Bildir(satirlar.Length == 1 ? "Davetli eklendi." : $"{satirlar.Length} satır davetli eklendi.");
        return Don("/davetliler");
    }

    [HttpPost("davetliler/{did:int}")]
    public async Task<IActionResult> DavetliGuncelle(int did, Taraf taraf, Katilim katilim, int kisiSayisi, string ad = "", string not = "")
    {
        Acik();
        var d = await Db.Davetliler.FirstOrDefaultAsync(x => x.Id == did && x.RezervasyonId == R.Id) ?? throw new KuralHatasi("Davetli bulunamadı.");
        if (kisiSayisi is < 1 or > 50) throw new KuralHatasi("Kişi sayısı 1 ile 50 arasında olmalı.");
        d.Ad = Zorunlu(ad, 80, "Davetli adı");
        d.Taraf = taraf; d.Katilim = katilim; d.KisiSayisi = kisiSayisi;
        d.Not = Sinirla(not, 200, "Not");
        var masadanKalkti = false;
        if (d.MasaId is { } mid)
        {
            var m = await Db.Masalar.Include(x => x.Davetliler).FirstAsync(x => x.Id == mid);
            // Gelmeyen ya da masaya artık sığmayan davetli yerinden kalkar.
            if (katilim == Katilim.Gelmiyor || m.Davetliler.Sum(x => x.KisiSayisi) > m.Kapasite) { d.MasaId = null; masadanKalkti = true; }
        }
        await Db.SaveChangesAsync();
        Bildir(masadanKalkti ? $"{d.Ad} kaydedildi ve masadan kaldırıldı." : $"{d.Ad} kaydedildi.");
        return Don("/davetliler");
    }

    [HttpPost("davetliler/{did:int}/sil")]
    public async Task<IActionResult> DavetliSil(int did)
    {
        Acik();
        await Db.Davetliler.Where(d => d.Id == did && d.RezervasyonId == R.Id).ExecuteDeleteAsync();
        Bildir("Davetli silindi.");
        return Don("/davetliler");
    }

    // ---------- Masa düzeni (sayfa JSON ile konuşur) ----------

    [HttpGet("masalar")]
    public async Task<IActionResult> Masalar()
    {
        await Db.Entry(R).Collection(r => r.Davetliler).LoadAsync();
        await Db.Entry(R).Collection(r => r.Masalar).LoadAsync();
        return View(R);
    }

    private async Task<Masa> MasaGetir(int mid) =>
        await Db.Masalar.Include(m => m.Davetliler).FirstOrDefaultAsync(m => m.Id == mid && m.RezervasyonId == R.Id) ?? throw new KuralHatasi("Masa bulunamadı.");

    private static object MasaJson(Masa m) => new { id = m.Id, ad = m.Ad, tur = (int)m.Tur, x = m.X, y = m.Y, kapasite = m.Kapasite };

    [HttpPost("masalar/diz")]
    public async Task<IActionResult> MasaDiz(int adet, int kapasite)
    {
        Acik();
        if (adet is < 1 or > MasaDizici.EnCokMasa) throw new KuralHatasi($"1 ile {MasaDizici.EnCokMasa} arasında masa dizebilirsin.");
        if (kapasite is < 2 or > 20) throw new KuralHatasi("Masa başına 2 ile 20 kişi olabilir.");
        await using var islem = await Db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        await Db.Davetliler.Where(d => d.RezervasyonId == R.Id).ExecuteUpdateAsync(g => g.SetProperty(d => d.MasaId, (int?)null));
        await Db.Masalar.Where(m => m.RezervasyonId == R.Id).ExecuteDeleteAsync();
        foreach (var m in MasaDizici.Diz(adet, kapasite)) { m.RezervasyonId = R.Id; Db.Masalar.Add(m); }
        await Db.SaveChangesAsync();
        await islem.CommitAsync();
        Bildir($"{adet} masa pistin çevresine dizildi.");
        return Don("/masalar");
    }

    [HttpPost("masalar/ekle")]
    public async Task<IActionResult> MasaEkle(MasaTuru tur)
    {
        Acik();
        var adlar = await Db.Masalar.Where(m => m.RezervasyonId == R.Id).Select(m => m.Ad).ToListAsync();
        if (adlar.Count > MasaDizici.EnCokMasa) throw new KuralHatasi("Plan doldu, daha fazla masa eklenemez.");
        var no = Enumerable.Range(1, 200).First(n => !adlar.Contains(n.ToString()));
        var m = new Masa { RezervasyonId = R.Id, Ad = no.ToString(), Tur = tur == MasaTuru.Uzun ? MasaTuru.Uzun : MasaTuru.Yuvarlak, Kapasite = tur == MasaTuru.Uzun ? 12 : 10, X = 500, Y = 560 };
        Db.Masalar.Add(m);
        await Db.SaveChangesAsync();
        return Json(MasaJson(m));
    }

    [HttpPost("masalar/{mid:int}/tasi")]
    public async Task<IActionResult> MasaTasi(int mid, int x, int y)
    {
        Acik();
        var m = await MasaGetir(mid);
        m.X = Math.Clamp(x, 30, MasaDizici.En - 30);
        m.Y = Math.Clamp(y, 30, MasaDizici.Boy - 30);
        await Db.SaveChangesAsync();
        return Json(MasaJson(m));
    }

    [HttpPost("masalar/{mid:int}/guncelle")]
    public async Task<IActionResult> MasaGuncelle(int mid, int kapasite, string ad = "")
    {
        Acik();
        var m = await MasaGetir(mid);
        var oturan = m.Davetliler.Sum(d => d.KisiSayisi);
        if (kapasite is < 1 or > 40) throw new KuralHatasi("Masa 1 ile 40 kişilik olabilir.");
        if (kapasite < oturan) throw new KuralHatasi($"Masada {oturan} kişi oturuyor; kapasite bundan az olamaz.");
        m.Ad = Zorunlu(ad, 30, "Masa adı");
        m.Kapasite = kapasite;
        await Db.SaveChangesAsync();
        return Json(MasaJson(m));
    }

    [HttpPost("masalar/{mid:int}/sil")]
    public async Task<IActionResult> MasaSil(int mid)
    {
        Acik();
        Db.Masalar.Remove(await MasaGetir(mid));
        await Db.SaveChangesAsync();
        return Json(new { tamam = true });
    }

    /// <summary>masa = 0 ise davetli yerinden kalkar.</summary>
    [HttpPost("masalar/oturt")]
    public async Task<IActionResult> Oturt(int davetli, int masa)
    {
        Acik();
        await using var islem = await Db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        var d = await Db.Davetliler.FirstOrDefaultAsync(x => x.Id == davetli && x.RezervasyonId == R.Id) ?? throw new KuralHatasi("Davetli bulunamadı.");
        if (masa == 0) d.MasaId = null;
        else
        {
            if (d.Katilim == Katilim.Gelmiyor) throw new KuralHatasi($"{d.Ad} gelmiyor olarak işaretli.");
            var m = await MasaGetir(masa);
            var bos = m.Kapasite - m.Davetliler.Where(x => x.Id != d.Id).Sum(x => x.KisiSayisi);
            if (d.KisiSayisi > bos) throw new KuralHatasi($"Masa {m.Ad} için yer yetmiyor: {bos} boş sandalye var, {d.Ad} {d.KisiSayisi} kişi.");
            d.MasaId = m.Id;
        }
        await Db.SaveChangesAsync();
        await islem.CommitAsync();
        return Json(new { davetli = d.Id, masa = d.MasaId });
    }

    /// <summary>Yersiz davetlileri, kendi tarafının oturduğu masalara öncelik vererek yerleştirir.</summary>
    [HttpPost("masalar/otomatik")]
    public async Task<IActionResult> OtomatikOturt()
    {
        Acik();
        await using var islem = await Db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        var masalar = await Db.Masalar.Include(m => m.Davetliler).Where(m => m.RezervasyonId == R.Id && m.Tur != MasaTuru.Gelin).ToListAsync();
        if (masalar.Count == 0) throw new KuralHatasi("Önce masaları diz.");
        var yersiz = await Db.Davetliler.Where(d => d.RezervasyonId == R.Id && d.MasaId == null && d.Katilim != Katilim.Gelmiyor).ToListAsync();
        int Bos(Masa m) => m.Kapasite - m.Davetliler.Sum(d => d.KisiSayisi);
        int oturan = 0, sigmayan = 0;
        foreach (var d in yersiz.OrderByDescending(d => d.KisiSayisi).ThenBy(d => d.Taraf))
        {
            var m = masalar.Where(m => Bos(m) >= d.KisiSayisi)
                .OrderByDescending(m => m.Davetliler.Count > 0 && m.Davetliler.All(x => x.Taraf == d.Taraf))
                .ThenByDescending(m => m.Davetliler.Count == 0)
                .ThenBy(m => Bos(m) - d.KisiSayisi).FirstOrDefault();
            if (m == null) { sigmayan++; continue; }
            d.MasaId = m.Id;
            if (!m.Davetliler.Contains(d)) m.Davetliler.Add(d);
            oturan++;
        }
        await Db.SaveChangesAsync();
        await islem.CommitAsync();
        Bildir(oturan == 0 && sigmayan == 0 ? "Herkesin yeri hazır." : $"{oturan} davetli yerleşti." + (sigmayan > 0 ? $" {sigmayan} davetliye yer kalmadı, masa ekle." : ""));
        return Don("/masalar");
    }

    // ---------- Akış ----------

    [HttpGet("akis")]
    public async Task<IActionResult> Akis()
    {
        await Db.Entry(R).Collection(r => r.Akis).LoadAsync();
        R.Akis = R.Akis.OrderBy(a => a.SiraDakikasi).ThenBy(a => a.Id).ToList();
        return View(R);
    }

    [HttpPost("akis")]
    public async Task<IActionResult> AkisEkle(TimeOnly saat, string baslik = "", string sorumlu = "")
    {
        Acik();
        if (await Db.AkisAdimlari.CountAsync(a => a.RezervasyonId == R.Id) >= 60) throw new KuralHatasi("Akışa en fazla 60 adım eklenebilir.");
        Db.AkisAdimlari.Add(new() { RezervasyonId = R.Id, Saat = saat, Baslik = Zorunlu(baslik, 100, "Adım"), Sorumlu = Sinirla(sorumlu, 60, "Sorumlu") });
        await Db.SaveChangesAsync();
        Bildir("Adım eklendi.");
        return Don("/akis");
    }

    [HttpPost("akis/{aid:int}/{islem}")]
    public async Task<IActionResult> AkisIslem(int aid, string islem)
    {
        Acik();
        var a = await Db.AkisAdimlari.FirstOrDefaultAsync(x => x.Id == aid && x.RezervasyonId == R.Id) ?? throw new KuralHatasi("Adım bulunamadı.");
        if (islem == "sil") Db.AkisAdimlari.Remove(a);
        else if (islem == "tamam") { YalnizSalon(); a.Tamam = !a.Tamam; }
        else return NotFound();
        await Db.SaveChangesAsync();
        return Don("/akis");
    }

    // ---------- Ekip (yalnız salon) ----------

    [HttpGet("ekip")]
    public async Task<IActionResult> Ekip()
    {
        if (!SalonMu) return NotFound();
        await Db.Entry(R).Collection(r => r.Gorevliler).Query().Include(g => g.Personel).LoadAsync();
        var secili = R.Gorevliler.Select(g => g.PersonelId).ToHashSet();
        var bostakiler = await Db.Personeller.Where(p => p.SalonId == R.SalonId && p.Aktif && !secili.Contains(p.Id)).ToListAsync();
        return View(new EkipEkrani(R, bostakiler.OrderBy(p => p.Gorev, Uzantilar.TrSira).ThenBy(p => p.Ad, Uzantilar.TrSira).ToList()));
    }

    [HttpPost("ekip")]
    public async Task<IActionResult> EkipEkle(int[] personel)
    {
        YalnizSalon();
        Acik();
        if (personel.Length == 0) throw new KuralHatasi("En az bir kişi seç.");
        var zatenVar = await Db.Gorevlendirmeler.Where(g => g.RezervasyonId == R.Id).Select(g => g.PersonelId).ToListAsync();
        var eklenecek = await Db.Personeller.Where(p => p.SalonId == R.SalonId && p.Aktif && personel.Contains(p.Id) && !zatenVar.Contains(p.Id)).ToListAsync();
        foreach (var p in eklenecek) Db.Gorevlendirmeler.Add(new() { RezervasyonId = R.Id, PersonelId = p.Id, Yevmiye = p.Yevmiye });
        await Db.SaveChangesAsync();
        Bildir($"{eklenecek.Count} kişi bu düğüne görevlendirildi.");
        return Don("/ekip");
    }

    [HttpPost("ekip/{gid:int}/cikar")]
    public async Task<IActionResult> EkipCikar(int gid)
    {
        YalnizSalon();
        var g = await Db.Gorevlendirmeler.FirstOrDefaultAsync(x => x.Id == gid && x.RezervasyonId == R.Id) ?? throw new KuralHatasi("Görev bulunamadı.");
        if (g.Odendi) throw new KuralHatasi("Yevmiyesi ödenmiş kişi çıkarılamaz. Önce ödemeyi geri al.");
        Db.Gorevlendirmeler.Remove(g);
        await Db.SaveChangesAsync();
        Bildir("Kişi ekipten çıkarıldı.");
        return Don("/ekip");
    }

    /// <summary>Ödenmemiş yevmiyeleri tek gider olarak kasaya işler; geri al ise bu düğünün yevmiye giderlerini siler.</summary>
    [HttpPost("ekip/yevmiye")]
    public async Task<IActionResult> Yevmiye(bool geriAl)
    {
        YalnizSalon();
        await using var islem = await Db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        var ekip = await Db.Gorevlendirmeler.Where(g => g.RezervasyonId == R.Id && g.Odendi == geriAl).ToListAsync();
        if (ekip.Count == 0) throw new KuralHatasi(geriAl ? "Geri alınacak ödeme yok." : "Ödenmemiş yevmiye yok.");
        foreach (var g in ekip) g.Odendi = !geriAl;
        if (geriAl)
            await Db.Hareketler.Where(h => h.RezervasyonId == R.Id && h.Kategori == "Personel yevmiyesi").ExecuteDeleteAsync();
        else
            Db.Hareketler.Add(new()
            {
                SalonId = R.SalonId, RezervasyonId = R.Id, Tur = HareketTuru.Gider, Kategori = "Personel yevmiyesi", Tutar = ekip.Sum(g => g.Yevmiye),
                Tarih = saat.Bugun(), Yontem = OdemeYontemi.Nakit, Aciklama = $"{ekip.Count} kişi, {R.Isimler}"
            });
        await Db.SaveChangesAsync();
        await islem.CommitAsync();
        Bildir(geriAl ? "Yevmiye ödemesi geri alındı." : $"{ekip.Sum(g => g.Yevmiye).Lira()} yevmiye gidere işlendi.");
        return Don("/ekip");
    }
}
