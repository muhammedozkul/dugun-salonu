using System.Net.Mail;
using System.Security.Claims;
using Kurdele.Web.Altyapi;
using Kurdele.Web.Modeller;
using Kurdele.Web.Servisler;
using Kurdele.Web.Veri;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace Kurdele.Web.Controllers;

public class GirisFormu
{
    public string Eposta { get; set; } = "";
    public string Sifre { get; set; } = "";
    public string Don { get; set; } = "";
}
public class KayitFormu
{
    public Rol Rol { get; set; } = Rol.Cift;
    public string AdSoyad { get; set; } = "";
    public string Eposta { get; set; } = "";
    public string Telefon { get; set; } = "";
    public string Sifre { get; set; } = "";
    public string Don { get; set; } = "";
}

public class HesapController(KurdeleDb db, IPasswordHasher<Kullanici> ozet, TimeProvider saat) : TabanController(db)
{
    private static readonly Kullanici Bos = new() { AdSoyad = "", Eposta = "" };

    [HttpGet("/giris")]
    public IActionResult Giris(string don = "") =>
        User.Identity!.IsAuthenticated ? Redirect(AnaKapi()) : View(new GirisFormu { Don = don });

    [HttpPost("/giris"), FormuGeriGosterir, EnableRateLimiting("giris")]
    public async Task<IActionResult> Giris(GirisFormu f)
    {
        var eposta = f.Eposta.Trim().ToLowerInvariant();
        var k = await Db.Kullanicilar.FirstOrDefaultAsync(x => x.Eposta == eposta);
        // Hesap yoksa da aynı hesaplama yapılır; süre farkından e-postanın kayıtlı olup olmadığı anlaşılmasın.
        if (k == null) ozet.HashPassword(Bos, f.Sifre);
        if (k == null || ozet.VerifyHashedPassword(k, k.SifreOzeti, f.Sifre) == PasswordVerificationResult.Failed)
            ModelState.AddModelError("Sifre", "E-posta ya da şifre yanlış.");
        else if (!k.Aktif)
            ModelState.AddModelError("Eposta", "Bu hesap kapatılmış. Platform yönetimiyle iletişime geç.");
        if (!ModelState.IsValid) return View(f);
        await OturumAc(k!);
        return LocalRedirect(Url.IsLocalUrl(f.Don) ? f.Don : AnaKapi(k!.Rol));
    }

    [HttpGet("/kayit")]
    public IActionResult Kayit(Rol rol = Rol.Cift, string don = "") =>
        User.Identity!.IsAuthenticated ? Redirect(AnaKapi()) : View(new KayitFormu { Rol = rol == Rol.Salon ? Rol.Salon : Rol.Cift, Don = don });

    [HttpPost("/kayit"), FormuGeriGosterir, EnableRateLimiting("giris")]
    public async Task<IActionResult> Kayit(KayitFormu f)
    {
        if (f.Rol is not (Rol.Cift or Rol.Salon)) return BadRequest();   // yönetici hesabı formdan açılamaz
        var eposta = f.Eposta.Trim().ToLowerInvariant();
        if (f.AdSoyad.Trim().Length is < 3 or > 80) ModelState.AddModelError("AdSoyad", "Adını ve soyadını yaz (3 ile 80 harf arası).");
        if (eposta.Length > 120 || !MailAddress.TryCreate(eposta, out var adres) || adres.Address != eposta || !adres.Host.Contains('.'))
            ModelState.AddModelError("Eposta", "Geçerli bir e-posta yaz. Örnek: ad@ornek.com");
        else if (await Db.Kullanicilar.AnyAsync(k => k.Eposta == eposta))
            ModelState.AddModelError("Eposta", "Bu e-posta kayıtlı. Giriş yapmayı dene.");
        if (!TelefonGecerli(f.Telefon)) ModelState.AddModelError("Telefon", "Telefonu 10 ya da 11 haneli yaz. Örnek: 0555 123 45 67");
        if (f.Sifre.Length is < 8 or > 100) ModelState.AddModelError("Sifre", "Şifre en az 8 karakter olmalı.");
        if (!ModelState.IsValid) return View(f);

        var yeni = new Kullanici { AdSoyad = f.AdSoyad.Trim(), Eposta = eposta, Telefon = f.Telefon.Trim(), Rol = f.Rol, Olusturuldu = saat.Simdi() };
        yeni.SifreOzeti = ozet.HashPassword(yeni, f.Sifre);
        Db.Kullanicilar.Add(yeni);
        await Db.SaveChangesAsync();
        await OturumAc(yeni);
        if (f.Rol == Rol.Salon)
        {
            Bildir("Hesabın hazır. Şimdi salonunu tanıtalım.");
            return Redirect("/panel/salonum");
        }
        return LocalRedirect(Url.IsLocalUrl(f.Don) ? f.Don : "/salonlar");
    }

    [HttpPost("/cikis")]
    public async Task<IActionResult> Cikis()
    {
        await HttpContext.SignOutAsync();
        return Redirect("/");
    }

    [HttpGet("/hesabim"), Authorize]
    public async Task<IActionResult> Hesabim() => View(await Db.Kullanicilar.FirstAsync(k => k.Id == KullaniciId));

    [HttpPost("/hesabim"), Authorize]
    public async Task<IActionResult> Hesabim(string adSoyad = "", string telefon = "")
    {
        var k = await Db.Kullanicilar.FirstAsync(x => x.Id == KullaniciId);
        k.AdSoyad = Zorunlu(adSoyad, 80, "Ad soyad");
        k.Telefon = TelefonGecerli(telefon) ? telefon.Trim() : throw new KuralHatasi("Telefonu 10 ya da 11 haneli yaz.");
        await Db.SaveChangesAsync();
        await OturumAc(k);
        Bildir("Bilgilerin kaydedildi.");
        return Redirect("/hesabim");
    }

    [HttpPost("/hesabim/sifre"), Authorize, EnableRateLimiting("giris")]
    public async Task<IActionResult> SifreDegistir(string eski = "", string yeni = "")
    {
        var k = await Db.Kullanicilar.FirstAsync(x => x.Id == KullaniciId);
        if (ozet.VerifyHashedPassword(k, k.SifreOzeti, eski) == PasswordVerificationResult.Failed) throw new KuralHatasi("Şimdiki şifren yanlış.");
        if (yeni.Length is < 8 or > 100) throw new KuralHatasi("Yeni şifre en az 8 karakter olmalı.");
        k.SifreOzeti = ozet.HashPassword(k, yeni);
        await Db.SaveChangesAsync();
        Bildir("Şifren değişti.");
        return Redirect("/hesabim");
    }

    [HttpGet("/bildirimler"), Authorize]
    public async Task<IActionResult> Bildirimler()
    {
        var liste = await Db.Bildirimler.AsNoTracking().Where(b => b.KullaniciId == KullaniciId).OrderByDescending(b => b.Id).Take(60).ToListAsync();
        await Db.Bildirimler.Where(b => b.KullaniciId == KullaniciId && !b.Okundu).ExecuteUpdateAsync(g => g.SetProperty(b => b.Okundu, true));
        return View(liste);
    }

    private static bool TelefonGecerli(string? t)
    {
        t ??= "";
        return t.Length <= 20 && t.All(c => char.IsAsciiDigit(c) || c is ' ' or '+' or '(' or ')' or '-') && t.Count(char.IsAsciiDigit) is >= 10 and <= 12;
    }

    private string AnaKapi() => AnaKapi(Enum.Parse<Rol>(User.FindFirstValue(ClaimTypes.Role)!));
    private static string AnaKapi(Rol r) => r switch { Rol.Salon => "/panel", Rol.Yonetici => "/yonetim", _ => "/taleplerim" };

    private Task OturumAc(Kullanici k) => HttpContext.SignInAsync(new ClaimsPrincipal(new ClaimsIdentity(
        [new(ClaimTypes.NameIdentifier, k.Id.ToString()), new(ClaimTypes.Name, k.AdSoyad), new(ClaimTypes.Role, k.Rol.ToString())],
        CookieAuthenticationDefaults.AuthenticationScheme)), new AuthenticationProperties { IsPersistent = true });
}
