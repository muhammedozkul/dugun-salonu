using Kurdele.Web.Altyapi;
using Kurdele.Web.Modeller;
using Kurdele.Web.Servisler;
using Kurdele.Web.Veri;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Kurdele.Web.Controllers;

public class AramaFormu
{
    public string Il { get; set; } = "";
    public SalonTuru? Tur { get; set; }
    public DateOnly? Tarih { get; set; }
    public Seans? Seans { get; set; }
    public int? Kisi { get; set; }
    public decimal? EnCok { get; set; }              // kişi başı üst sınır
    public Olanak[] Olanak { get; set; } = [];
    public string Sirala { get; set; } = "";
}

public record SalonKarti(Salon Salon, decimal? EnDusukKisiBasi, double? Puan, int YorumSayisi)
{
    public static SalonKarti Yap(Salon s) => new(s, s.Paketler.Where(p => p.Aktif).Select(p => (decimal?)p.KisiBasi).Min(),
        s.Yorumlar.Count == 0 ? null : s.Yorumlar.Average(y => y.Puan), s.Yorumlar.Count);
}
public record AnaSayfaEkrani(List<string> Iller, List<(DateOnly Tarih, int Bos)> Altinlar, List<SalonKarti> OneCikan, Dictionary<SalonTuru, int> Turler);
public record AramaEkrani(AramaFormu Form, List<string> Iller, List<SalonKarti> Sonuclar);
public record TeklifSecimi(DateOnly? Tarih, Seans Seans, int Kisi, int PaketId, int[] Ekstra);
public record SalonEkrani(SalonKarti Kart, TakvimAyi Takvim, TeklifSecimi Secim, bool Onizleme);

public class SalonlarController(KurdeleDb db, TakvimServisi takvim, RezervasyonServisi rezervasyon, Oturum oturum, TimeProvider saat) : TabanController(db)
{
    private IQueryable<Salon> Yayindakiler => Db.Salonlar.AsNoTracking().AsSplitQuery()
        .Include(s => s.Paketler).Include(s => s.Fotolar).Include(s => s.Yorumlar).Where(s => s.Durum == SalonDurumu.Yayinda);

    private async Task<List<string>> Iller() =>
        (await Db.Salonlar.Where(s => s.Durum == SalonDurumu.Yayinda).Select(s => s.Il).Distinct().ToListAsync()).Order(Uzantilar.TrSira).ToList();

    [HttpGet("/")]
    public async Task<IActionResult> AnaSayfa()
    {
        var kartlar = (await Yayindakiler.ToListAsync()).Select(SalonKarti.Yap).ToList();
        // Aynı türden üst üste gelmesin: her türün en yüksek puanlısı.
        var onde = kartlar.GroupBy(k => k.Salon.Tur).Select(g => g.OrderByDescending(k => k.Puan ?? 0).First())
            .OrderByDescending(k => k.Puan ?? 0).ToList();
        return View(new AnaSayfaEkrani(await Iller(), await takvim.YakinCumartesiler(6), onde,
            kartlar.GroupBy(k => k.Salon.Tur).ToDictionary(g => g.Key, g => g.Count())));
    }

    [HttpGet("/salonlar")]
    public async Task<IActionResult> Liste(AramaFormu f)
    {
        await takvim.SuresiDolanlariKapat();
        var sorgu = Yayindakiler;
        if (f.Il != "") sorgu = sorgu.Where(s => s.Il == f.Il);
        if (f.Tur is { } tur) sorgu = sorgu.Where(s => s.Tur == tur);
        if (f.Kisi is { } kisi) sorgu = sorgu.Where(s => s.EnAzKisi <= kisi && s.Kapasite >= kisi);
        var istenen = f.Olanak.Aggregate(Olanak.Yok, (a, b) => a | b);
        if (istenen != Olanak.Yok) sorgu = sorgu.Where(s => (s.Olanaklar & istenen) == istenen);
        if (f.Tarih is { } t)
        {
            // Seans seçilmediyse gündüz ya da akşamdan birinin boş olması yeter.
            var seanslar = f.Seans is { } x ? new[] { x } : [Seans.Gunduz, Seans.Aksam];
            var mesgul = (await Db.Rezervasyonlar
                    .Where(r => r.Tarih == t && (r.Durum == RezervasyonDurumu.Opsiyon || r.Durum == RezervasyonDurumu.Kesin || r.Durum == RezervasyonDurumu.Tamamlandi))
                    .Select(r => new { r.SalonId, r.Seans }).ToListAsync())
                .Concat(await Db.KapaliGunler.Where(k => k.Tarih == t).Select(k => new { k.SalonId, k.Seans }).ToListAsync())
                .Where(m => seanslar.Contains(m.Seans)).Distinct().GroupBy(m => m.SalonId)
                .Where(g => g.Count() == seanslar.Length).Select(g => g.Key).ToList();
            sorgu = sorgu.Where(s => !mesgul.Contains(s.Id));
        }
        var kartlar = (await sorgu.ToListAsync()).Select(SalonKarti.Yap)
            .Where(k => f.EnCok is not { } enCok || k.EnDusukKisiBasi <= enCok);
        kartlar = f.Sirala switch
        {
            "fiyat" => kartlar.OrderBy(k => k.EnDusukKisiBasi ?? decimal.MaxValue),
            "kapasite" => kartlar.OrderByDescending(k => k.Salon.Kapasite),
            _ => kartlar.OrderByDescending(k => k.Puan ?? 0).ThenByDescending(k => k.YorumSayisi)
        };
        return View(new AramaEkrani(f, await Iller(), kartlar.ToList()));
    }

    [HttpGet("/salon/{slug}")]
    public async Task<IActionResult> Detay(string slug, DateOnly? tarih, Seans? seans, int? kisi, int? paket, int[] ekstra)
    {
        var s = await Bul(slug);
        if (s == null) return NotFound();
        if (tarih <= saat.Bugun()) tarih = null;
        var paketler = s.Paketler.Where(p => p.Aktif).OrderBy(p => p.KisiBasi).ToList();
        var secim = new TeklifSecimi(tarih, seans ?? Seans.Aksam,
            Math.Clamp(kisi ?? Math.Min(200, s.Kapasite), s.EnAzKisi, s.Kapasite),
            paketler.FirstOrDefault(p => p.Id == paket)?.Id ?? paketler.ElementAtOrDefault(paketler.Count / 2)?.Id ?? 0, ekstra);
        return View(new SalonEkrani(SalonKarti.Yap(s), await takvim.Ay(s.Id, tarih ?? saat.Bugun()), secim, s.Durum != SalonDurumu.Yayinda));
    }

    /// <summary>Takvimde ay değişince yalnız bu parça yenilenir.</summary>
    [HttpGet("/salon/{slug}/takvim")]
    public async Task<IActionResult> Takvim(string slug, DateOnly ay)
    {
        var s = await Bul(slug);
        return s == null || ay.Year < 2000 || ay.Year > 2100 ? NotFound() : PartialView("_Takvim", await takvim.Ay(s.Id, ay));
    }

    [HttpGet("/salon/{slug}/hesapla")]
    public async Task<IActionResult> Hesapla(string slug, int paket, int[] ekstra, int kisi, DateOnly? tarih)
    {
        var s = await Bul(slug);
        if (s == null) return NotFound();
        // Tarih seçilmediyse hafta içi fiyatı gösterilir.
        var t = tarih ?? new DateOnly(2027, 1, 4);   // herhangi bir pazartesi
        var h = await rezervasyon.Hesapla(s.Id, paket, ekstra, kisi, t);
        var toplam = h.Kalemler.Sum(k => k.Tutar);
        return Json(new
        {
            toplam = toplam.Lira(), kisiBasi = Math.Round(toplam / kisi).Lira(),
            kapora = Math.Round(toplam * s.KaporaYuzdesi / 100m, 0, MidpointRounding.AwayFromZero).Lira(),
            kalemler = h.Kalemler.Select(k => new { ad = k.Ad, adet = k.Adet, tutar = k.Tutar.Lira() })
        });
    }

    [HttpPost("/salon/{slug}/teklif-iste"), Authorize(Roles = nameof(Rol.Cift))]
    public async Task<IActionResult> TeklifIste(string slug, Organizasyon tur, DateOnly? tarih, Seans seans, int kisi, int paket, int[] ekstra, string not = "")
    {
        var s = await Bul(slug);
        if (s == null) return NotFound();
        if (tarih is not { } t) throw new KuralHatasi("Önce takvimden boş bir gün seç.");
        var talep = await rezervasyon.TalepAc(KullaniciId, s.Id, tur, t, seans, kisi, paket, ekstra, Sinirla(not, 1000, "Not"));
        Bildir($"İsteğin {s.Ad} salonuna gitti. Teklif gelince burada göreceksin.");
        return Redirect($"/taleplerim#talep-{talep.Id}");
    }

    /// <summary>Yayında olmayan salonu yalnız sahibi ve yönetim ön izler.</summary>
    private async Task<Salon?> Bul(string slug)
    {
        var s = await Db.Salonlar.AsNoTracking().AsSplitQuery().Include(x => x.Paketler).Include(x => x.Ekstralar).Include(x => x.Fotolar)
            .Include(x => x.Yorumlar).FirstOrDefaultAsync(x => x.Slug == slug);
        if (s == null || s.Durum == SalonDurumu.Yayinda) return s;
        return oturum.YoneticiMi || oturum.SalonMu && s.SahipId == KullaniciId ? s : null;
    }
}

public class GenelController(FotoServisi foto) : Controller
{
    [HttpGet("/foto/{ad}")]
    public IActionResult Foto(string ad)
    {
        if (foto.Bul(ad) is not { } f) return NotFound();
        Response.Headers.CacheControl = "public,max-age=31536000,immutable";
        return PhysicalFile(f.Yol, f.Tur);
    }

    [Route("/hata/{kod:int}"), IgnoreAntiforgeryToken]
    public IActionResult Hata(int kod)
    {
        Response.StatusCode = kod is >= 400 and < 600 ? kod : 404;
        return View("Hata", Response.StatusCode);
    }
}
