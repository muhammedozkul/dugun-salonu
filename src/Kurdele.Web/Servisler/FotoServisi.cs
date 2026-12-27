using Kurdele.Web.Altyapi;

namespace Kurdele.Web.Servisler;

public class FotoServisi(IConfiguration ayar, IWebHostEnvironment ortam)
{
    public const int EnBuyukBoy = 6 * 1024 * 1024;
    private string Klasor => Path.Combine(VeriYolu.Klasor(ayar, ortam), "fotolar");

    /// <summary>Uzantıya güvenmez, dosyanın ilk baytlarına bakar. Adı kendisi üretir.</summary>
    public async Task<string> Kaydet(IFormFile dosya)
    {
        if (dosya.Length is 0 or > EnBuyukBoy) throw new KuralHatasi("Fotoğraf en fazla 6 MB olabilir.");
        var bas = new byte[12];
        await using (var oku = dosya.OpenReadStream())
            if (await oku.ReadAtLeastAsync(bas, 12, throwOnEndOfStream: false) < 12) throw new KuralHatasi("Bu dosya bir fotoğraf değil.");
        var uzanti = Tur(bas) ?? throw new KuralHatasi("Yalnız JPG, PNG ya da WebP fotoğraf yüklenebilir.");
        Directory.CreateDirectory(Klasor);
        var ad = $"{Guid.NewGuid():N}{uzanti}";
        await using var yaz = File.Create(Path.Combine(Klasor, ad));
        await dosya.CopyToAsync(yaz);
        return ad;
    }

    public (string Yol, string Tur)? Bul(string ad)
    {
        // Path.GetFileName: "../../" ile klasör dışına çıkılamaz.
        if (ad != Path.GetFileName(ad)) return null;
        var yol = Path.Combine(Klasor, ad);
        var tur = Path.GetExtension(ad) switch { ".jpg" => "image/jpeg", ".png" => "image/png", ".webp" => "image/webp", _ => null };
        return tur != null && File.Exists(yol) ? (yol, tur) : null;
    }

    public void Sil(string ad)
    {
        if (Bul(ad) is { } f) File.Delete(f.Yol);
    }

    private static string? Tur(byte[] b) =>
        b is [0xFF, 0xD8, 0xFF, ..] ? ".jpg"
        : b is [0x89, 0x50, 0x4E, 0x47, ..] ? ".png"
        : b is [0x52, 0x49, 0x46, 0x46, _, _, _, _, 0x57, 0x45, 0x42, 0x50, ..] ? ".webp" : null;
}

public static class VeriYolu
{
    /// <summary>Veritabanı, fotoğraflar ve oturum anahtarları tek klasörde: yedeklemek için onu kopyalamak yeter.</summary>
    public static string Klasor(IConfiguration ayar, IWebHostEnvironment ortam) =>
        ayar["VeriKlasoru"] is { Length: > 0 } k ? Path.GetFullPath(k) : Path.Combine(ortam.ContentRootPath, "kayitlar");
}
