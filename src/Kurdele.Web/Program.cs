using System.Globalization;
using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Text.Unicode;
using System.Threading.RateLimiting;
using Kurdele.Web.Altyapi;
using Kurdele.Web.Modeller;
using Kurdele.Web.Servisler;
using Kurdele.Web.Veri;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

var kurucu = WebApplication.CreateBuilder(args);
var s = kurucu.Services;
var veri = VeriYolu.Klasor(kurucu.Configuration, kurucu.Environment);
Directory.CreateDirectory(veri);

s.AddDbContext<KurdeleDb>(o => o.UseSqlite($"Data Source={Path.Combine(veri, "kurdele.db")};Foreign Keys=True;Default Timeout=10"));
s.AddSingleton(TimeProvider.System);
s.AddHttpContextAccessor();
s.AddScoped<TakvimServisi>();
s.AddScoped<BildirimServisi>();
s.AddScoped<RezervasyonServisi>();
s.AddScoped<FotoServisi>();
s.AddScoped<Oturum>();
s.AddSingleton<IPasswordHasher<Kullanici>, PasswordHasher<Kullanici>>();
s.AddDataProtection().PersistKeysToFileSystem(new DirectoryInfo(Path.Combine(veri, "anahtarlar"))).SetApplicationName("Kurdele");

s.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(o =>
{
    o.LoginPath = "/giris";
    o.AccessDeniedPath = "/hata/403";
    o.ReturnUrlParameter = "don";
    o.Cookie.Name = "kurdele";
    o.Cookie.SameSite = SameSiteMode.Lax;
    o.ExpireTimeSpan = TimeSpan.FromDays(14);
    // Kapatılan hesabın açık oturumu da hemen düşsün.
    o.Events.OnValidatePrincipal = async c =>
    {
        var id = c.Principal!.Id();
        var db = c.HttpContext.RequestServices.GetRequiredService<KurdeleDb>();
        var gecerli = await db.Kullanicilar.AnyAsync(k => k.Id == id && k.Aktif);
        if (!gecerli) { c.RejectPrincipal(); await c.HttpContext.SignOutAsync(); }
    };
});
s.AddAuthorization();

// Şifre denemelerini yavaşlat: adres başına dakikada 10 giriş/kayıt isteği.
s.AddRateLimiter(o =>
{
    o.RejectionStatusCode = 429;
    o.AddPolicy("giris", c => HttpMethods.IsPost(c.Request.Method)
        ? RateLimitPartition.GetFixedWindowLimiter(c.Connection.RemoteIpAddress?.ToString() ?? "?",
            _ => new() { PermitLimit = 10, Window = TimeSpan.FromMinutes(1) })
        : RateLimitPartition.GetNoLimiter("oku"));
});

s.AddControllersWithViews(o =>
{
    o.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());   // her POST formu sahtecilik jetonu ister
    o.Filters.Add<KuralSuzgeci>();
    o.ModelBinderProviders.Insert(0, new ParaBinderSaglayici());
    o.ModelMetadataDetailsProviders.Add(new BosMetinSaglayici());
    o.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true;
    var m = o.ModelBindingMessageProvider;
    m.SetAttemptedValueIsInvalidAccessor((d, _) => $"\"{d}\" burada geçerli değil.");
    m.SetNonPropertyAttemptedValueIsInvalidAccessor(d => $"\"{d}\" burada geçerli değil.");
    m.SetValueMustNotBeNullAccessor(_ => "Boş bırakılan bir alan var.");
    m.SetValueIsInvalidAccessor(d => $"\"{d}\" burada geçerli değil.");
    m.SetMissingBindRequiredValueAccessor(_ => "Eksik bir alan var.");
});
s.AddAntiforgery(o => { o.HeaderName = "X-Jeton"; o.Cookie.Name = "kurdele-jeton"; });
// Türkçe harfler HTML içinde &#x131; yerine olduğu gibi yazılsın.
s.Configure<Microsoft.Extensions.WebEncoders.WebEncoderOptions>(o => o.TextEncoderSettings = new TextEncoderSettings(UnicodeRanges.All));
s.AddRouting(o => o.LowercaseUrls = true);

var uygulama = kurucu.Build();

CultureInfo.DefaultThreadCurrentCulture = CultureInfo.DefaultThreadCurrentUICulture = Uzantilar.Tr;

using (var kapsam = uygulama.Services.CreateScope())
{
    var db = kapsam.ServiceProvider.GetRequiredService<KurdeleDb>();
    db.Database.Migrate();
    db.Database.ExecuteSqlRaw("PRAGMA journal_mode=WAL;");
    if (uygulama.Configuration.GetValue<bool>("OrnekVeri"))
        await OrnekVeri.Yukle(db, kapsam.ServiceProvider.GetRequiredService<IPasswordHasher<Kullanici>>(), TimeProvider.System);
}

if (!uygulama.Environment.IsDevelopment()) uygulama.UseExceptionHandler("/hata/500");
uygulama.UseStatusCodePagesWithReExecute("/hata/{0}");
uygulama.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new("tr-TR"), SupportedCultures = [Uzantilar.Tr], SupportedUICultures = [Uzantilar.Tr], RequestCultureProviders = []
});
uygulama.Use(async (c, sonra) =>
{
    var h = c.Response.Headers;
    h.ContentSecurityPolicy = "default-src 'self'; img-src 'self' data: blob:; style-src 'self' 'unsafe-inline'; object-src 'none'; base-uri 'self'; form-action 'self'; frame-ancestors 'self'";
    h.XContentTypeOptions = "nosniff";
    h["Referrer-Policy"] = "same-origin";
    await sonra();
});
uygulama.UseStaticFiles();
uygulama.UseRouting();
uygulama.UseRateLimiter();
uygulama.UseAuthentication();
uygulama.UseAuthorization();
uygulama.MapControllers();
uygulama.Run();

public partial class Program;   // testler uygulamayı bu sınıf üzerinden açar
