using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Reflection;
using System.Security.Claims;
using System.Text;
using Kurdele.Web.Modeller;

namespace Kurdele.Web.Altyapi;

/// <summary>Kullanıcıya gösterilecek kural hatası: "Bu tarih az önce doldu" gibi.</summary>
public class KuralHatasi(string mesaj) : Exception(mesaj);

public static class Uzantilar
{
    public static readonly CultureInfo Tr = CultureInfo.GetCultureInfo("tr-TR");
    public static readonly StringComparer TrSira = StringComparer.Create(Tr, ignoreCase: true);
    private static readonly TimeZoneInfo Istanbul = TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul");

    /// <summary>Sunucu nerede olursa olsun Türkiye saatine göre bugün.</summary>
    public static DateOnly Bugun(this TimeProvider saat) => DateOnly.FromDateTime(saat.Simdi());
    public static DateTime Simdi(this TimeProvider saat) =>
        TimeZoneInfo.ConvertTime(saat.GetUtcNow(), Istanbul).DateTime;

    public static string Lira(this decimal tutar) =>
        (tutar < 0 ? "−" : "") + "₺" + Math.Abs(tutar).ToString(tutar == Math.Truncate(tutar) ? "N0" : "N2", Tr);

    /// <summary>Düzenleme kutusuna yazılacak biçim: kuruş varsa kaybolmaz.</summary>
    public static string Girdi(this decimal t) => t.ToString(t == Math.Truncate(t) ? "N0" : "N2", Tr);

    public static string Uzun(this DateOnly t) => t.ToString("d MMMM yyyy, dddd", Tr);
    public static string Orta(this DateOnly t) => t.ToString("d MMMM yyyy", Tr);
    public static string Kisa(this DateOnly t) => t.ToString("d MMM yyyy", Tr);
    public static string Iso(this DateOnly t) => t.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    public static DateOnly AyBasi(this DateOnly t) => new(t.Year, t.Month, 1);
    public static bool HaftaSonu(this DateOnly t) => t.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday;

    /// <summary>[Display(Name = "...")] içindeki Türkçe adı verir.</summary>
    public static string Yazi(this Enum deger) =>
        deger.GetType().GetField(deger.ToString())?.GetCustomAttribute<DisplayAttribute>()?.Name ?? deger.ToString();

    /// <summary>Salonun ilk fotoğrafı; yoksa türüne göre kendi çizimimiz.</summary>
    public static string Kapak(this Salon s) => s.Fotolar.Count > 0
        ? $"/foto/{s.Fotolar.OrderBy(f => f.Id).First().Dosya}" : $"/img/sahne/{s.Tur.ToString().ToLowerInvariant()}-{Math.Clamp(s.SahneNo, 1, 3)}.svg";

    public static int Id(this ClaimsPrincipal k) => int.Parse(k.FindFirstValue(ClaimTypes.NameIdentifier)!);

    public static string Slug(string metin)
    {
        var s = new StringBuilder();
        foreach (var c in metin.ToLower(Tr))
        {
            var h = c switch { 'ç' => 'c', 'ğ' => 'g', 'ı' => 'i', 'ö' => 'o', 'ş' => 's', 'ü' => 'u', 'â' => 'a', 'î' => 'i', 'û' => 'u', _ => c };
            if (h is >= 'a' and <= 'z' or >= '0' and <= '9') s.Append(h);
            else if (s.Length > 0 && s[^1] != '-') s.Append('-');
        }
        var sonuc = s.ToString().Trim('-');
        return sonuc.Length == 0 ? "salon" : sonuc[..Math.Min(sonuc.Length, 60)].Trim('-');
    }
}

public static class Sabitler
{
    public static readonly string[] Iller =
    [
        "Adana","Adıyaman","Afyonkarahisar","Ağrı","Aksaray","Amasya","Ankara","Antalya","Ardahan","Artvin","Aydın","Balıkesir",
        "Bartın","Batman","Bayburt","Bilecik","Bingöl","Bitlis","Bolu","Burdur","Bursa","Çanakkale","Çankırı","Çorum","Denizli",
        "Diyarbakır","Düzce","Edirne","Elazığ","Erzincan","Erzurum","Eskişehir","Gaziantep","Giresun","Gümüşhane","Hakkâri","Hatay",
        "Iğdır","Isparta","İstanbul","İzmir","Kahramanmaraş","Karabük","Karaman","Kars","Kastamonu","Kayseri","Kırıkkale","Kırklareli",
        "Kırşehir","Kilis","Kocaeli","Konya","Kütahya","Malatya","Manisa","Mardin","Mersin","Muğla","Muş","Nevşehir","Niğde","Ordu",
        "Osmaniye","Rize","Sakarya","Samsun","Siirt","Sinop","Sivas","Şanlıurfa","Şırnak","Tekirdağ","Tokat","Trabzon","Tunceli",
        "Uşak","Van","Yalova","Yozgat","Zonguldak"
    ];
    public static readonly string[] Gorevler =
        ["Salon şefi", "Garson", "Aşçı", "Komi", "DJ", "Işık ve ses", "Karşılama", "Güvenlik", "Vale", "Temizlik", "Fotoğrafçı"];
    public static readonly string[] GiderKategorileri =
        ["Mutfak malzemesi", "Personel yevmiyesi", "Kira", "Elektrik, su, gaz", "Süsleme", "Bakım ve onarım", "Vergi", "Reklam", "Diğer gider"];
}
