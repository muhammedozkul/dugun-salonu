using Kurdele.Web.Altyapi;
using Kurdele.Web.Modeller;
using Kurdele.Web.Servisler;
using Kurdele.Web.Veri;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Kurdele.Web.Controllers;

public record YonetimSatiri(Salon Salon, int Dugun, decimal Hacim);
public record YonetimEkrani(List<YonetimSatiri> Salonlar, int CiftSayisi, int AcikTalep, int KesinDugun, decimal Hacim);

[Authorize(Roles = nameof(Rol.Yonetici)), Route("yonetim")]
public class YonetimController(KurdeleDb db, BildirimServisi bildirim) : TabanController(db)
{
    [HttpGet("")]
    public async Task<IActionResult> Salonlar()
    {
        var salonlar = await Db.Salonlar.AsNoTracking().AsSplitQuery().Include(s => s.Sahip).Include(s => s.Paketler).Include(s => s.Yorumlar).ToListAsync();
        var rez = await Db.Rezervasyonlar.AsNoTracking().Where(r => r.Durum == RezervasyonDurumu.Kesin || r.Durum == RezervasyonDurumu.Tamamlandi)
            .Select(r => new { r.SalonId, r.Toplam }).ToListAsync();
        var grup = rez.ToLookup(r => r.SalonId, r => r.Toplam);
        return View(new YonetimEkrani(
            salonlar.OrderBy(s => s.Durum == SalonDurumu.OnayBekliyor ? 0 : 1).ThenBy(s => s.Ad, Uzantilar.TrSira)
                .Select(s => new YonetimSatiri(s, grup[s.Id].Count(), grup[s.Id].Sum())).ToList(),
            await Db.Kullanicilar.CountAsync(k => k.Rol == Rol.Cift),
            await Db.Talepler.CountAsync(t => t.Durum == TalepDurumu.Bekliyor || t.Durum == TalepDurumu.TeklifVerildi), rez.Count, rez.Sum(r => r.Toplam)));
    }

    [HttpPost("salon/{id:int}/{islem}")]
    public async Task<IActionResult> Durum(int id, string islem, string not = "")
    {
        var s = await Db.Salonlar.Include(x => x.Paketler).FirstOrDefaultAsync(x => x.Id == id) ?? throw new KuralHatasi("Salon bulunamadı.");
        not = Sinirla(not, 500, "Not");
        switch (islem)
        {
            case "yayinla":
                if (!s.Paketler.Any(p => p.Aktif)) throw new KuralHatasi("Paketi olmayan salon yayınlanamaz.");
                (s.Durum, s.YoneticiNotu) = (SalonDurumu.Yayinda, "");
                bildirim.Ekle(s.SahipId, $"{s.Ad} yayında! Çiftler artık teklif isteyebilir.", $"/salon/{s.Slug}");
                break;
            case "duzeltme":
                if (not == "") throw new KuralHatasi("Neyin düzeltileceğini yaz.");
                (s.Durum, s.YoneticiNotu) = (SalonDurumu.DuzeltmeIstendi, not);
                bildirim.Ekle(s.SahipId, "Başvurunda düzeltme istendi. Nota bak.", "/panel/salonum");
                break;
            case "askiya-al":
                if (not == "") throw new KuralHatasi("Askıya alma nedenini yaz.");
                (s.Durum, s.YoneticiNotu) = (SalonDurumu.Askida, not);
                bildirim.Ekle(s.SahipId, $"{s.Ad} askıya alındı. Kayıtlı düğünlerin etkilenmedi.", "/panel/salonum");
                break;
            default: return NotFound();
        }
        await Db.SaveChangesAsync();
        Bildir($"{s.Ad}: {s.Durum.Yazi().ToLower(Uzantilar.Tr)}.");
        return Redirect("/yonetim");
    }

    [HttpGet("uyeler")]
    public async Task<IActionResult> Uyeler(string ara = "")
    {
        var hepsi = await Db.Kullanicilar.AsNoTracking().OrderByDescending(k => k.Id).ToListAsync();
        if (ara.Trim() is { Length: > 0 } a)
            hepsi = hepsi.Where(k => Uzantilar.Tr.CompareInfo.IndexOf($"{k.AdSoyad} {k.Eposta}", a, System.Globalization.CompareOptions.IgnoreCase) >= 0).ToList();
        ViewBag.Ara = ara;
        return View(hepsi.Take(200).ToList());
    }

    [HttpPost("uyeler/{id:int}")]
    public async Task<IActionResult> UyeDurumu(int id, bool aktif)
    {
        var k = await Db.Kullanicilar.FirstOrDefaultAsync(x => x.Id == id) ?? throw new KuralHatasi("Üye bulunamadı.");
        if (k.Rol == Rol.Yonetici) throw new KuralHatasi("Yönetici hesabı buradan kapatılamaz.");
        k.Aktif = aktif;
        // Sahibi giremeyen salon teklif de alamaz; hesap yeniden açılınca salonu yönetim elle yayınlar.
        if (!aktif && await Db.Salonlar.FirstOrDefaultAsync(s => s.SahipId == id && s.Durum == SalonDurumu.Yayinda) is { } salon)
            (salon.Durum, salon.YoneticiNotu) = (SalonDurumu.Askida, "Hesap kapatıldığı için yayından kalktı.");
        await Db.SaveChangesAsync();
        Bildir($"{k.AdSoyad} hesabı {(aktif ? "açıldı" : "kapatıldı")}.");
        return Redirect("/yonetim/uyeler");
    }
}
