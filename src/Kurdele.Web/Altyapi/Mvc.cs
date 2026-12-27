using System.Globalization;
using System.Text.RegularExpressions;
using Kurdele.Web.Modeller;
using Kurdele.Web.Veri;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Metadata;
using Microsoft.AspNetCore.Razor.TagHelpers;
using Microsoft.EntityFrameworkCore;

namespace Kurdele.Web.Altyapi;

/// <summary>"1.250,50", "1250,50", "1250.50" ve "1.250" yazımlarının hepsini doğru okur.</summary>
public partial class ParaBinder : IModelBinder
{
    [GeneratedRegex(@"^\d{1,3}(\.\d{3})+$")] private static partial Regex BinlikNoktali();

    public static bool Oku(string? metin, out decimal tutar)
    {
        var s = (metin ?? "").Replace("₺", "").Replace("TL", "").Replace(" ", "").Replace("\u00a0", "").Trim();
        if (s.Contains(',')) s = s.Replace(".", "").Replace(',', '.');
        else if (BinlikNoktali().IsMatch(s)) s = s.Replace(".", "");
        return decimal.TryParse(s, NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out tutar)
            && Math.Abs(tutar) <= 1_000_000_000;
    }

    public Task BindModelAsync(ModelBindingContext c)
    {
        var deger = c.ValueProvider.GetValue(c.ModelName);
        if (deger == ValueProviderResult.None) return Task.CompletedTask;
        c.ModelState.SetModelValue(c.ModelName, deger);
        if (string.IsNullOrWhiteSpace(deger.FirstValue))
        {
            if (Nullable.GetUnderlyingType(c.ModelType) != null) c.Result = ModelBindingResult.Success(null);
            else c.ModelState.AddModelError(c.ModelName, "Tutarı yaz.");
        }
        else if (Oku(deger.FirstValue, out var t)) c.Result = ModelBindingResult.Success(t);
        else c.ModelState.AddModelError(c.ModelName, "Tutar anlaşılmadı. Örnek: 12.500 ya da 12.500,50");
        return Task.CompletedTask;
    }
}

public class ParaBinderSaglayici : IModelBinderProvider
{
    public IModelBinder? GetBinder(ModelBinderProviderContext c) =>
        c.Metadata.UnderlyingOrModelType == typeof(decimal) ? new ParaBinder() : null;
}

/// <summary>Boş bırakılan metin kutusu null değil "" gelsin.</summary>
public class BosMetinSaglayici : IDisplayMetadataProvider
{
    public void CreateDisplayMetadata(DisplayMetadataProviderContext c) => c.DisplayMetadata.ConvertEmptyStringToNull = false;
}

/// <summary>Formu hatayla birlikte dolu olarak geri gösteren action'lar bunu kullanır; süzgeç onlara karışmaz.</summary>
[AttributeUsage(AttributeTargets.Method)]
public class FormuGeriGosterirAttribute : Attribute;

/// <summary>KuralHatasi'nı tek yerde yakalar: sayfaysa geldiği yere mesajla döner, JSON isteğiyse 422 verir.</summary>
public class KuralSuzgeci : IActionFilter, IExceptionFilter
{
    public void OnActionExecuting(ActionExecutingContext c)
    {
        if (!HttpMethods.IsPost(c.HttpContext.Request.Method) || c.ModelState.IsValid) return;
        if (c.ActionDescriptor.EndpointMetadata.OfType<FormuGeriGosterirAttribute>().Any()) return;
        c.Result = Cevap(c, c.ModelState.Values.SelectMany(v => v.Errors).First().ErrorMessage);
    }

    public void OnActionExecuted(ActionExecutedContext c) { }

    public void OnException(ExceptionContext c)
    {
        if (c.Exception is not KuralHatasi h) return;
        c.Result = Cevap(c, h.Message);
        c.ExceptionHandled = true;
    }

    private static IActionResult Cevap(ActionContext c, string mesaj)
    {
        var istek = c.HttpContext.Request;
        if (istek.Headers.Accept.ToString().Contains("json"))
            return new ObjectResult(new { hata = mesaj }) { StatusCode = 422 };

        var bellek = c.HttpContext.RequestServices.GetRequiredService<Microsoft.AspNetCore.Mvc.ViewFeatures.ITempDataDictionaryFactory>()
            .GetTempData(c.HttpContext);
        bellek["Hata"] = mesaj;
        // Yalnız kendi sitemizdeki bir sayfaya döneriz; adres dışarıdan gelse bile alan adı kullanılmaz.
        var geri = Uri.TryCreate(istek.Headers.Referer, UriKind.Absolute, out var u) && u.Authority == istek.Host.Value ? u.PathAndQuery : "/";
        return new LocalRedirectResult(geri);
    }
}

[HtmlTargetElement("simge")]
public class SimgeTagHelper : TagHelper
{
    public string Ad { get; set; } = "";
    public override void Process(TagHelperContext context, TagHelperOutput o)
    {
        o.TagName = "svg";
        o.TagMode = TagMode.StartTagAndEndTag;
        var sinif = o.Attributes["class"]?.Value?.ToString();
        o.Attributes.SetAttribute("class", $"simge {sinif}".Trim());
        o.Attributes.SetAttribute("aria-hidden", "true");
        o.Content.SetHtmlContent($"<use href=\"/img/simgeler.svg#{Ad}\"></use>");
    }
}

/// <summary>Üst menünün ihtiyaç duyduğu bilgiler; bir istek boyunca bir kez okunur.</summary>
public class Oturum(KurdeleDb db, IHttpContextAccessor http)
{
    private Salon? _salon;
    private bool _salonOkundu;
    private int? _okunmamis;

    private System.Security.Claims.ClaimsPrincipal? K => http.HttpContext?.User;
    public bool Girisli => K?.Identity?.IsAuthenticated == true;
    public string Ad => K?.Identity?.Name ?? "";
    public bool CiftMi => K?.IsInRole(nameof(Rol.Cift)) == true;
    public bool SalonMu => K?.IsInRole(nameof(Rol.Salon)) == true;
    public bool YoneticiMi => K?.IsInRole(nameof(Rol.Yonetici)) == true;

    public async Task<int> Okunmamis() =>
        _okunmamis ??= Girisli ? await db.Bildirimler.CountAsync(b => b.KullaniciId == K!.Id() && !b.Okundu) : 0;

    public async Task<Salon?> Salon()
    {
        if (!_salonOkundu && SalonMu)
            _salon = await db.Salonlar.FirstOrDefaultAsync(s => s.SahipId == K!.Id());
        _salonOkundu = true;
        return _salon;
    }
}

public abstract class TabanController(KurdeleDb db) : Controller
{
    protected KurdeleDb Db => db;
    protected int KullaniciId => User.Id();
    protected void Bildir(string mesaj) => TempData["Mesaj"] = mesaj;

    /// <summary>Metni kırpar; çok uzunsa kaydetmek yerine söyler.</summary>
    protected static string Sinirla(string? metin, int enCok, string alan)
    {
        var s = (metin ?? "").Trim();
        return s.Length <= enCok ? s : throw new KuralHatasi($"{alan} en fazla {enCok} karakter olabilir.");
    }
    protected static string Zorunlu(string? metin, int enCok, string alan)
    {
        var s = Sinirla(metin, enCok, alan);
        return s.Length > 0 ? s : throw new KuralHatasi($"{alan} boş bırakılamaz.");
    }
}

/// <summary>&lt;durum deger="r.Durum" /&gt; → kurdele ucu biçiminde renkli etiket.</summary>
[HtmlTargetElement("durum")]
public class DurumTagHelper : TagHelper
{
    public Enum? Deger { get; set; }
    public override void Process(TagHelperContext context, TagHelperOutput o)
    {
        var renk = Deger switch
        {
            RezervasyonDurumu.Kesin or RezervasyonDurumu.Tamamlandi or TalepDurumu.KabulEdildi or SalonDurumu.Yayinda or Katilim.Geliyor => "iyi",
            RezervasyonDurumu.Opsiyon or TalepDurumu.TeklifVerildi or SalonDurumu.OnayBekliyor => "altin",
            RezervasyonDurumu.Iptal or TalepDurumu.Reddedildi or TalepDurumu.TarihDoldu or SalonDurumu.DuzeltmeIstendi or SalonDurumu.Askida or Katilim.Gelmiyor => "kotu",
            _ => ""
        };
        o.TagName = "span";
        o.TagMode = TagMode.StartTagAndEndTag;
        o.Attributes.SetAttribute("class", $"durum {renk}".Trim());
        o.Content.SetContent(Deger?.Yazi() ?? "");
    }
}

/// <summary>
/// ASP.NET, action adresi elle yazılmış formlara sahtecilik (CSRF) jetonunu eklemez.
/// Bu yardımcı her POST formuna ekler; yeni form yazarken unutulamaz.
/// </summary>
[HtmlTargetElement("form", Attributes = "action")]
public class JetonTagHelper(Microsoft.AspNetCore.Mvc.ViewFeatures.IHtmlGenerator uretici) : TagHelper
{
    [HtmlAttributeNotBound, Microsoft.AspNetCore.Mvc.ViewFeatures.ViewContext]
    public Microsoft.AspNetCore.Mvc.Rendering.ViewContext Sayfa { get; set; } = null!;

    public override void Process(TagHelperContext context, TagHelperOutput o)
    {
        if (string.Equals(context.AllAttributes["method"]?.Value?.ToString(), "post", StringComparison.OrdinalIgnoreCase))
            o.PostContent.AppendHtml(uretici.GenerateAntiforgery(Sayfa));
    }
}
