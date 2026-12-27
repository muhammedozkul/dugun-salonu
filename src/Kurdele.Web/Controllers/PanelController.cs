using Kurdele.Web.Altyapi;
using Kurdele.Web.Modeller;
using Kurdele.Web.Servisler;
using Kurdele.Web.Veri;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;

namespace Kurdele.Web.Controllers;

public record GecikenTaksit(Rezervasyon R, OdemePlani.Satir Satir);
public record PanelOzeti(Salon Salon, DateOnly Bugun, List<Rezervasyon> Yaklasan, List<Rezervasyon> KaporaBekleyen, List<GecikenTaksit> Geciken,
    List<Rezervasyon> IadeBekleyen, List<Rezervasyon> Tamamlanacaklar, int AcikTalep, decimal BuAyGelir, decimal BuAyGider, decimal ToplamAlacak);
public record PanelTakvimi(Salon Salon, TakvimAyi Ay);
public record TalepSatiri(Talep Talep, string PaketAdi, List<string> Ekstralar, bool Bos);
public record RezervasyonListesi(List<Rezervasyon> Liste, string Ara, string Durum);
public record KasaEkrani(DateOnly Ay, List<KasaHareketi> Hareketler, List<(DateOnly Ay, decimal Gelir, decimal Gider)> Aylar, DateOnly Bugun);
public record SalonumEkrani(Salon? Salon, SalonFormu Form);

public class YeniRezervasyonFormu
{
    public string BirinciAd { get; set; } = "";
    public string IkinciAd { get; set; } = "";
    public string Telefon { get; set; } = "";
    public string Eposta { get; set; } = "";
    public Organizasyon Tur { get; set; }
    public DateOnly? Tarih { get; set; }
    public Seans Seans { get; set; } = Seans.Aksam;
    public int Kisi { get; set; }
    public int Paket { get; set; }
    public int[] Ekstra { get; set; } = [];
    public decimal? Tutar { get; set; }
}

public class SalonFormu
{
    public string Ad { get; set; } = "";
    public SalonTuru Tur { get; set; }
    public string Il { get; set; } = "";
    public string Ilce { get; set; } = "";
    public string Adres { get; set; } = "";
    public string Aciklama { get; set; } = "";
    public string Unvan { get; set; } = "";
    public string VergiNo { get; set; } = "";
    public int EnAzKisi { get; set; } = 50;
    public int Kapasite { get; set; } = 300;
    public Olanak[] Olanak { get; set; } = [];
    public int HaftaSonuFarki { get; set; } = 10;
    public int KaporaYuzdesi { get; set; } = 20;
    public int KesintiYuzdesi { get; set; } = 10;
    public int OpsiyonGun { get; set; } = 3;

    public static SalonFormu Doldur(Salon s) => new()
    {
        Ad = s.Ad, Tur = s.Tur, Il = s.Il, Ilce = s.Ilce, Adres = s.Adres, Aciklama = s.Aciklama, Unvan = s.Unvan, VergiNo = s.VergiNo, EnAzKisi = s.EnAzKisi,
        Kapasite = s.Kapasite, Olanak = Enum.GetValues<Olanak>().Where(o => o != 0 && s.Olanaklar.HasFlag(o)).ToArray(), HaftaSonuFarki = s.HaftaSonuFarki,
        KaporaYuzdesi = s.KaporaYuzdesi, KesintiYuzdesi = s.KesintiYuzdesi, OpsiyonGun = s.OpsiyonGun
    };
}

[Authorize(Roles = nameof(Rol.Salon)), Route("panel")]
public class PanelController(KurdeleDb db, Oturum oturum, TakvimServisi takvim, RezervasyonServisi servis, FotoServisi foto, TimeProvider saat) : TabanController(db)
{
    private Salon S = null!;
    private DateOnly Bugun => saat.Bugun();

    public override async Task OnActionExecutionAsync(ActionExecutingContext c, ActionExecutionDelegate sonra)
    {
        // Salonunu henüz tanıtmamış hesap önce o sayfaya gider.
        if (await oturum.Salon() is { } s) S = s;
        else if (RouteData.Values["action"] is not nameof(Salonum)) { c.Result = Redirect("/panel/salonum"); return; }
        await takvim.SuresiDolanlariKapat();
        await sonra();
    }

    private IQueryable<Rezervasyon> Rezervasyonlar => Db.Rezervasyonlar.AsNoTracking().AsSplitQuery()
        .Include(r => r.Hareketler).Include(r => r.Taksitler).Where(r => r.SalonId == S.Id);

    [HttpGet("")]
    public async Task<IActionResult> Ozet()
    {
        var hepsi = await Rezervasyonlar.ToListAsync();
        var acik = hepsi.Where(r => r.Gecerli).ToList();
        var geciken = acik.Where(r => r.Durum != RezervasyonDurumu.Opsiyon)
            .SelectMany(r => OdemePlani.Dagit(r.Taksitler, r.Odenen, Bugun).Where(x => x.Gecikti).Select(x => new GecikenTaksit(r, x)))
            .OrderBy(x => x.Satir.Taksit.Vade).ToList();
        var ayBasi = Bugun.AyBasi();
        var ay = await Db.Hareketler.Where(h => h.SalonId == S.Id && h.Tarih >= ayBasi).Select(h => new { h.Tur, h.Tutar }).ToListAsync();
        return View(new PanelOzeti(S, Bugun,
            acik.Where(r => r.Tarih >= Bugun && r.Durum == RezervasyonDurumu.Kesin).OrderBy(r => r.Tarih).ThenBy(r => r.Seans).Take(6).ToList(),
            acik.Where(r => r.Durum == RezervasyonDurumu.Opsiyon).OrderBy(r => r.OpsiyonSon).ToList(), geciken,
            hepsi.Where(r => r.IadeEdilecek > 0).ToList(),
            acik.Where(r => r.Durum == RezervasyonDurumu.Kesin && r.Tarih < Bugun).OrderBy(r => r.Tarih).ToList(),
            await Db.Talepler.CountAsync(t => t.SalonId == S.Id && t.Durum == TalepDurumu.Bekliyor),
            ay.Sum(h => h.Tur == HareketTuru.Gelir ? h.Tutar : h.Tur == HareketTuru.Iade ? -h.Tutar : 0),
            ay.Where(h => h.Tur == HareketTuru.Gider).Sum(h => h.Tutar), acik.Sum(r => r.Kalan)));
    }

    // ---------- Takvim ----------

    [HttpGet("takvim")]
    public async Task<IActionResult> Takvim(DateOnly? ay)
    {
        var secili = ay is { Year: > 2000 and < 2100 } a ? a : Bugun;
        return View(new PanelTakvimi(S, await takvim.Ay(S.Id, secili)));
    }

    [HttpPost("takvim/kapat")]
    public async Task<IActionResult> GunKapat(DateOnly tarih, Seans seans, string neden = "")
    {
        if (tarih <= Bugun) throw new KuralHatasi("Geçmiş bir gün kapatılamaz.");
        if (!await takvim.BosMu(S.Id, tarih, seans)) throw new KuralHatasi("Bu seans zaten dolu ya da kapalı.");
        Db.KapaliGunler.Add(new() { SalonId = S.Id, Tarih = tarih, Seans = seans, Neden = Sinirla(neden, 80, "Neden") });
        await Db.SaveChangesAsync();
        Bildir($"{tarih.Orta()} {seans.Yazi().ToLower(Uzantilar.Tr)} seansı kapatıldı.");
        return Redirect($"/panel/takvim?ay={tarih.AyBasi().Iso()}");
    }

    [HttpPost("takvim/ac")]
    public async Task<IActionResult> GunAc(int id)
    {
        var k = await Db.KapaliGunler.FirstOrDefaultAsync(x => x.Id == id && x.SalonId == S.Id) ?? throw new KuralHatasi("Kayıt bulunamadı.");
        Db.KapaliGunler.Remove(k);
        await Db.SaveChangesAsync();
        Bildir($"{k.Tarih.Orta()} yeniden rezervasyona açıldı.");
        return Redirect($"/panel/takvim?ay={k.Tarih.AyBasi().Iso()}");
    }

    // ---------- Talepler ----------

    [HttpGet("talepler")]
    public async Task<IActionResult> Talepler()
    {
        var talepler = await Db.Talepler.AsNoTracking().Include(t => t.Cift).Where(t => t.SalonId == S.Id).OrderByDescending(t => t.Id).Take(100).ToListAsync();
        var paketler = await Db.Paketler.Where(p => p.SalonId == S.Id).ToDictionaryAsync(p => p.Id, p => p.Ad);
        var ekstralar = await Db.Ekstralar.Where(e => e.SalonId == S.Id).ToDictionaryAsync(e => e.Id, e => e.Ad);
        var satirlar = new List<TalepSatiri>();
        foreach (var t in talepler)
            satirlar.Add(new(t, paketler.GetValueOrDefault(t.PaketId, "Silinmiş paket"),
                t.EkstraDizisi.Select(e => ekstralar.GetValueOrDefault(e, "")).Where(a => a != "").ToList(),
                t.Durum is TalepDurumu.Bekliyor or TalepDurumu.TeklifVerildi && t.Tarih > Bugun && await takvim.BosMu(S.Id, t.Tarih, t.Seans)));
        return View(satirlar);
    }

    [HttpPost("talepler/{id:int}/teklif")]
    public async Task<IActionResult> TeklifVer(int id, decimal tutar, int gecerlilik, string not = "")
    {
        await servis.TeklifVer(S.Id, id, tutar, Sinirla(not, 1000, "Not"), gecerlilik);
        Bildir($"{tutar.Lira()} teklif gönderildi.");
        return Redirect("/panel/talepler");
    }

    [HttpPost("talepler/{id:int}/reddet")]
    public async Task<IActionResult> Reddet(int id, string neden = "")
    {
        await servis.TalepReddet(S.Id, id, Sinirla(neden, 500, "Neden"));
        Bildir("Talep reddedildi, çifte haber verildi.");
        return Redirect("/panel/talepler");
    }

    // ---------- Rezervasyonlar ----------

    [HttpGet("rezervasyonlar")]
    public async Task<IActionResult> Liste(string ara = "", string durum = "yaklasan")
    {
        var hepsi = await Rezervasyonlar.ToListAsync();
        IEnumerable<Rezervasyon> l = durum switch
        {
            "gecmis" => hepsi.Where(r => r.Gecerli && r.Tarih < Bugun).OrderByDescending(r => r.Tarih),
            "iptal" => hepsi.Where(r => !r.Gecerli).OrderByDescending(r => r.Id),
            _ => hepsi.Where(r => r.Gecerli && r.Tarih >= Bugun).OrderBy(r => r.Tarih).ThenBy(r => r.Seans)
        };
        if (ara.Trim() is { Length: > 0 } a)
            l = l.Where(r => Uzantilar.Tr.CompareInfo.IndexOf($"{r.Isimler} {r.Telefon} {r.SozlesmeNo}", a, System.Globalization.CompareOptions.IgnoreCase) >= 0);
        return View(new RezervasyonListesi(l.ToList(), ara, durum));
    }

    private async Task<IActionResult> YeniEkrani(YeniRezervasyonFormu f)
    {
        await Db.Entry(S).Collection(s => s.Paketler).LoadAsync();
        await Db.Entry(S).Collection(s => s.Ekstralar).LoadAsync();
        ViewBag.Salon = S;
        return View("Yeni", f);
    }

    [HttpGet("rezervasyonlar/yeni")]
    public Task<IActionResult> Yeni(DateOnly? tarih, Seans? seans) =>
        YeniEkrani(new() { Tarih = tarih, Seans = seans ?? Seans.Aksam, Kisi = Math.Clamp(200, S.EnAzKisi, S.Kapasite) });

    [HttpPost("rezervasyonlar/yeni"), FormuGeriGosterir]
    public async Task<IActionResult> Yeni(YeniRezervasyonFormu f)
    {
        if (f.Tarih == null) ModelState.AddModelError("Tarih", "Tarih seç.");
        if (ModelState.IsValid)
            try
            {
                var r = await servis.ElleAc(S.Id, new()
                {
                    BirinciAd = Zorunlu(f.BirinciAd, 80, "Ad"), IkinciAd = Sinirla(f.IkinciAd, 80, "İkinci ad"), Telefon = Sinirla(f.Telefon, 20, "Telefon"),
                    Eposta = Sinirla(f.Eposta, 120, "E-posta"), Tur = f.Tur, Tarih = f.Tarih!.Value, Seans = f.Seans, KisiSayisi = f.Kisi
                }, f.Paket, f.Ekstra, f.Tutar);
                Bildir("Kayıt açıldı. Kaporayı işlediğinde tarih kesinleşir.");
                return Redirect($"/dugun/{r.Id}");
            }
            catch (KuralHatasi h)
            {
                Db.ChangeTracker.Clear();
                Db.Attach(S);
                ModelState.AddModelError("", h.Message);
            }
        return await YeniEkrani(f);
    }

    // ---------- Kasa ----------

    [HttpGet("kasa")]
    public async Task<IActionResult> Kasa(DateOnly? ay)
    {
        var secili = (ay is { Year: > 2000 and < 2100 } a ? a : Bugun).AyBasi();
        var ilk = secili.AddMonths(-11);
        var son = secili.AddMonths(1);
        var hepsi = await Db.Hareketler.AsNoTracking().Include(h => h.Rezervasyon).Where(h => h.SalonId == S.Id && h.Tarih >= ilk && h.Tarih < son).ToListAsync();
        var aylar = Enumerable.Range(0, 12).Select(i => ilk.AddMonths(i)).Select(m =>
        {
            var bu = hepsi.Where(h => h.Tarih.AyBasi() == m).ToList();
            return (m, bu.Sum(h => h.Tur == HareketTuru.Gelir ? h.Tutar : h.Tur == HareketTuru.Iade ? -h.Tutar : 0), bu.Where(h => h.Tur == HareketTuru.Gider).Sum(h => h.Tutar));
        }).ToList();
        return View(new KasaEkrani(secili, hepsi.Where(h => h.Tarih >= secili).OrderByDescending(h => h.Tarih).ThenByDescending(h => h.Id).ToList(), aylar, Bugun));
    }

    [HttpPost("kasa")]
    public async Task<IActionResult> KasaEkle(HareketTuru tur, decimal tutar, DateOnly tarih, OdemeYontemi yontem, string kategori = "", string aciklama = "")
    {
        if (tur == HareketTuru.Iade) throw new KuralHatasi("İade, iptal edilen düğünün sayfasından işlenir.");
        if (tutar <= 0) throw new KuralHatasi("Tutar sıfırdan büyük olmalı.");
        if (tarih > Bugun || tarih < Bugun.AddYears(-5)) throw new KuralHatasi("Tarih bugün ya da geçmişte bir gün olmalı.");
        Db.Hareketler.Add(new()
        {
            SalonId = S.Id, Tur = tur, Tutar = tutar, Tarih = tarih, Yontem = yontem,
            Kategori = tur == HareketTuru.Gelir ? "Diğer gelir" : Sabitler.GiderKategorileri.Contains(kategori) ? kategori : "Diğer gider", Aciklama = Sinirla(aciklama, 200, "Açıklama")
        });
        await Db.SaveChangesAsync();
        Bildir($"{tutar.Lira()} {tur.Yazi().ToLower(Uzantilar.Tr)} kaydedildi.");
        return Redirect($"/panel/kasa?ay={tarih.AyBasi().Iso()}");
    }

    [HttpPost("kasa/{id:int}/sil")]
    public async Task<IActionResult> KasaSil(int id)
    {
        var h = await Db.Hareketler.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id && x.SalonId == S.Id) ?? throw new KuralHatasi("Kayıt bulunamadı.");
        if (h.RezervasyonId != null) throw new KuralHatasi("Bu kayıt bir düğüne bağlı; düğünün kendi sayfasından silinir.");
        await servis.HareketSil(S.Id, id);
        Bildir("Kayıt silindi.");
        return Redirect($"/panel/kasa?ay={h.Tarih.AyBasi().Iso()}");
    }

    // ---------- Personel ----------

    [HttpGet("personel")]
    public async Task<IActionResult> Personel()
    {
        var liste = await Db.Personeller.AsNoTracking().AsSplitQuery().Include(p => p.Gorevler).ThenInclude(g => g.Rezervasyon).Where(p => p.SalonId == S.Id).ToListAsync();
        ViewBag.Bugun = Bugun;
        return View(liste.OrderByDescending(p => p.Aktif).ThenBy(p => p.Ad, Uzantilar.TrSira).ToList());
    }

    /// <summary>id = 0 yeni kişi ekler, değilse günceller.</summary>
    [HttpPost("personel/{id:int}")]
    public async Task<IActionResult> PersonelKaydet(int id, decimal yevmiye, bool aktif, string ad = "", string gorev = "", string telefon = "")
    {
        if (yevmiye < 0) throw new KuralHatasi("Yevmiye eksi olamaz.");
        var p = id == 0 ? new Personel { SalonId = S.Id, Ad = "", Gorev = "" }
            : await Db.Personeller.FirstOrDefaultAsync(x => x.Id == id && x.SalonId == S.Id) ?? throw new KuralHatasi("Kişi bulunamadı.");
        p.Ad = Zorunlu(ad, 80, "Ad");
        p.Gorev = Zorunlu(gorev, 40, "Görev");
        p.Telefon = Sinirla(telefon, 20, "Telefon");
        p.Yevmiye = yevmiye;
        p.Aktif = id == 0 || aktif;
        if (id == 0) Db.Personeller.Add(p);
        await Db.SaveChangesAsync();
        Bildir($"{p.Ad} kaydedildi.");
        return Redirect("/panel/personel");
    }

    // ---------- Salon bilgileri, paketler, fotoğraflar ----------

    private async Task<IActionResult> SalonumEkrani(SalonFormu? f = null)
    {
        var salon = S == null ? null : await Db.Salonlar.AsNoTracking().AsSplitQuery().Include(s => s.Paketler).Include(s => s.Ekstralar).Include(s => s.Fotolar)
            .Include(s => s.Yorumlar).FirstAsync(s => s.Id == S.Id);
        return View("Salonum", new SalonumEkrani(salon, f ?? (salon == null ? new() : SalonFormu.Doldur(salon))));
    }

    [HttpGet("salonum")]
    public Task<IActionResult> Salonum() => SalonumEkrani();

    [HttpPost("salonum"), FormuGeriGosterir]
    public async Task<IActionResult> Salonum(SalonFormu f)
    {
        void Yanlis(string alan, string mesaj) => ModelState.AddModelError(alan, mesaj);
        if (f.Ad.Trim().Length is < 3 or > 60) Yanlis("Ad", "Salon adı 3 ile 60 harf arasında olmalı.");
        if (!Sabitler.Iller.Contains(f.Il)) Yanlis("Il", "Listeden bir il seç.");
        if (f.Ilce.Trim().Length is < 2 or > 40) Yanlis("Ilce", "İlçeyi yaz.");
        if (f.Adres.Length > 300) Yanlis("Adres", "Adres en fazla 300 karakter olabilir.");
        if (f.Aciklama.Length > 2000) Yanlis("Aciklama", "Tanıtım en fazla 2000 karakter olabilir.");
        if (f.Unvan.Length > 150) Yanlis("Unvan", "Unvan en fazla 150 karakter olabilir.");
        if (f.VergiNo.Trim() is { Length: > 0 } v && (v.Length is < 10 or > 11 || !v.All(char.IsAsciiDigit))) Yanlis("VergiNo", "Vergi numarası 10, TC kimlik numarası 11 hanelidir.");
        if (f.EnAzKisi < 1 || f.Kapasite > 5000 || f.EnAzKisi >= f.Kapasite) Yanlis("Kapasite", "En az kişi, kapasiteden küçük olmalı; kapasite en fazla 5000.");
        if (f.HaftaSonuFarki is < 0 or > 100) Yanlis("HaftaSonuFarki", "0 ile 100 arasında olmalı.");
        if (f.KaporaYuzdesi is < 5 or > 50) Yanlis("KaporaYuzdesi", "Kapora %5 ile %50 arasında olabilir.");
        if (f.KesintiYuzdesi is < 0 or > 50) Yanlis("KesintiYuzdesi", "Kesinti %0 ile %50 arasında olabilir.");
        if (f.OpsiyonGun is < 1 or > 14) Yanlis("OpsiyonGun", "Tarih 1 ile 14 gün tutulabilir.");
        if (!ModelState.IsValid) return await SalonumEkrani(f);

        var yeni = S == null;
        var s = S ?? new Salon { SahipId = KullaniciId, Ad = "", Slug = "", Il = "", Ilce = "", SahneNo = KullaniciId % 3 + 1 };
        s.Ad = f.Ad.Trim(); s.Tur = f.Tur; s.Il = f.Il; s.Ilce = f.Ilce.Trim(); s.Adres = f.Adres.Trim(); s.Aciklama = f.Aciklama.Trim().Replace("\r", "");
        s.Unvan = f.Unvan.Trim(); s.VergiNo = f.VergiNo.Trim(); s.EnAzKisi = f.EnAzKisi; s.Kapasite = f.Kapasite;
        s.Olanaklar = f.Olanak.Aggregate(Olanak.Yok, (a, b) => a | b);
        s.HaftaSonuFarki = f.HaftaSonuFarki; s.KaporaYuzdesi = f.KaporaYuzdesi; s.KesintiYuzdesi = f.KesintiYuzdesi; s.OpsiyonGun = f.OpsiyonGun;
        if (yeni)
        {
            var kok = Uzantilar.Slug(s.Ad);
            s.Slug = kok;
            for (var n = 2; await Db.Salonlar.AnyAsync(x => x.Slug == s.Slug); n++) s.Slug = $"{kok}-{n}";
            Db.Salonlar.Add(s);
        }
        else if (s.Durum == SalonDurumu.DuzeltmeIstendi) { s.Durum = SalonDurumu.OnayBekliyor; s.YoneticiNotu = ""; }
        await Db.SaveChangesAsync();
        Bildir(yeni ? "Salonun kaydedildi. Şimdi en az bir paket ekle; onaydan sonra yayına çıkar." : "Salon bilgileri kaydedildi.");
        return Redirect(yeni ? "/panel/salonum#paketler" : "/panel/salonum");
    }

    [HttpPost("salonum/paket/{id:int}")]
    public async Task<IActionResult> PaketKaydet(int id, decimal kisiBasi, decimal sabitUcret, bool aktif, string ad = "", string icerik = "")
    {
        if (kisiBasi < 0 || sabitUcret < 0 || kisiBasi + sabitUcret == 0) throw new KuralHatasi("Pakete kişi başı ya da sabit bir ücret yaz.");
        if (id == 0 && await Db.Paketler.CountAsync(p => p.SalonId == S.Id) >= 12) throw new KuralHatasi("En fazla 12 paket eklenebilir.");
        var p = id == 0 ? new Paket { SalonId = S.Id, Ad = "" } : await Db.Paketler.FirstOrDefaultAsync(x => x.Id == id && x.SalonId == S.Id) ?? throw new KuralHatasi("Paket bulunamadı.");
        p.Ad = Zorunlu(ad, 40, "Paket adı"); p.KisiBasi = kisiBasi; p.SabitUcret = sabitUcret;
        p.Icerik = Sinirla(icerik, 1000, "İçerik").Replace("\r", ""); p.Aktif = id == 0 || aktif;
        if (id == 0) Db.Paketler.Add(p);
        await Db.SaveChangesAsync();
        Bildir($"{p.Ad} paketi kaydedildi.");
        return Redirect("/panel/salonum#paketler");
    }

    [HttpPost("salonum/ekstra/{id:int}")]
    public async Task<IActionResult> EkstraKaydet(int id, decimal fiyat, bool kisiBasiMi, bool aktif, string ad = "")
    {
        if (fiyat <= 0) throw new KuralHatasi("Ek hizmetin fiyatını yaz.");
        if (id == 0 && await Db.Ekstralar.CountAsync(p => p.SalonId == S.Id) >= 30) throw new KuralHatasi("En fazla 30 ek hizmet eklenebilir.");
        var e = id == 0 ? new Ekstra { SalonId = S.Id, Ad = "" } : await Db.Ekstralar.FirstOrDefaultAsync(x => x.Id == id && x.SalonId == S.Id) ?? throw new KuralHatasi("Ek hizmet bulunamadı.");
        e.Ad = Zorunlu(ad, 60, "Ek hizmet adı"); e.Fiyat = fiyat; e.KisiBasiMi = kisiBasiMi; e.Aktif = id == 0 || aktif;
        if (id == 0) Db.Ekstralar.Add(e);
        await Db.SaveChangesAsync();
        Bildir($"{e.Ad} kaydedildi.");
        return Redirect("/panel/salonum#ekstralar");
    }

    [HttpPost("salonum/foto"), RequestSizeLimit(40_000_000)]
    public async Task<IActionResult> FotoYukle(List<IFormFile> dosyalar)
    {
        if (dosyalar.Count == 0) throw new KuralHatasi("Bir fotoğraf seç.");
        if (await Db.Fotolar.CountAsync(f => f.SalonId == S.Id) + dosyalar.Count > 8) throw new KuralHatasi("Bir salonun en fazla 8 fotoğrafı olabilir.");
        foreach (var d in dosyalar)
        {
            Db.Fotolar.Add(new() { SalonId = S.Id, Dosya = await foto.Kaydet(d) });
            await Db.SaveChangesAsync();
        }
        Bildir($"{dosyalar.Count} fotoğraf eklendi.");
        return Redirect("/panel/salonum#fotograflar");
    }

    [HttpPost("salonum/foto/{id:int}/sil")]
    public async Task<IActionResult> FotoSil(int id)
    {
        var f = await Db.Fotolar.FirstOrDefaultAsync(x => x.Id == id && x.SalonId == S.Id) ?? throw new KuralHatasi("Fotoğraf bulunamadı.");
        Db.Fotolar.Remove(f);
        await Db.SaveChangesAsync();
        foto.Sil(f.Dosya);
        Bildir("Fotoğraf silindi.");
        return Redirect("/panel/salonum#fotograflar");
    }

    [HttpPost("salonum/yorum/{id:int}")]
    public async Task<IActionResult> YorumCevapla(int id, string cevap = "")
    {
        var y = await Db.Yorumlar.FirstOrDefaultAsync(x => x.Id == id && x.SalonId == S.Id) ?? throw new KuralHatasi("Yorum bulunamadı.");
        y.Cevap = Sinirla(cevap, 500, "Cevap");
        await Db.SaveChangesAsync();
        Bildir("Cevabın yayınlandı.");
        return Redirect("/panel/salonum#yorumlar");
    }
}
