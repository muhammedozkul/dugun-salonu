using Kurdele.Web.Modeller;

namespace Kurdele.Web.Servisler;

/// <summary>
/// Salon planı 1000 × 700 birim. Sahne üstte ortada, pist onun önünde; masalar pistin çevresine dizilir.
/// </summary>
public static class MasaDizici
{
    public const int En = 1000, Boy = 700, EnCokMasa = 90;

    public static List<Masa> Diz(int adet, int kapasite)
    {
        adet = Math.Clamp(adet, 1, EnCokMasa);
        // Masa sayısı arttıkça aralık daralır.
        var aralik = adet <= 16 ? 130 : adet <= 32 ? 105 : adet <= 52 ? 88 : 70;
        var yerler = new List<(int X, int Y)>();
        for (var y = aralik / 2 + 10; y <= Boy - aralik / 2; y += aralik)
            for (var x = aralik / 2 + 10; x <= En - aralik / 2; x += aralik)
                if (!Yasak(x, y, aralik / 2)) yerler.Add((x, y));

        // Pistin merkezine en yakın yerler önce dolar.
        var masalar = yerler.OrderBy(p => Math.Pow(p.X - 500, 2) + Math.Pow(p.Y - 280, 2)).Take(adet)
            .OrderBy(p => p.Y).ThenBy(p => p.X)
            .Select((p, i) => new Masa { Ad = $"{i + 1}", Tur = MasaTuru.Yuvarlak, X = p.X, Y = p.Y, Kapasite = kapasite }).ToList();
        masalar.Insert(0, new() { Ad = "Gelin & damat", Tur = MasaTuru.Gelin, X = 500, Y = 130, Kapasite = 4 });
        return masalar;
    }

    // Sahne (340-660, 0-90), gelin masası ve pist (330-670, 180-420)
    private static bool Yasak(int x, int y, int yaricap) =>
        x + yaricap > 325 && x - yaricap < 675 && y - yaricap < 425;
}
