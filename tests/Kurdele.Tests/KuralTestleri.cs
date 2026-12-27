using Kurdele.Web.Altyapi;
using Kurdele.Web.Modeller;
using Kurdele.Web.Servisler;

namespace Kurdele.Tests;

/// <summary>Veritabanı istemeyen saf hesaplar.</summary>
public class KuralTestleri
{
    private static readonly DateOnly Bugun = new(2027, 1, 4);

    private static Salon SalonYap(int haftaSonu = 0) => new()
    {
        Ad = "Test", Slug = "test", Il = "İzmir", Ilce = "Konak", HaftaSonuFarki = haftaSonu, EnAzKisi = 50, Kapasite = 500
    };
    private static readonly Paket Gumus = new() { Ad = "Gümüş", KisiBasi = 900, SabitUcret = 40_000 };

    [Fact]
    public void HaftaSonuFarki_yalniz_pakete_eklenir()
    {
        var cumartesi = new DateOnly(2027, 6, 5);
        Ekstra[] ekstra = [new() { Ad = "Canlı müzik", Fiyat = 30_000 }, new() { Ad = "Çerez", Fiyat = 50, KisiBasiMi = true }];
        var k = FiyatHesabi.Kalemler(SalonYap(10), Gumus, ekstra, 200, cumartesi);
        // paket 180.000 + 40.000 = 220.000, fark 22.000, müzik 30.000, çerez 10.000
        Assert.Equal(282_000, k.Sum(x => x.Tutar));
        Assert.Equal(260_000, FiyatHesabi.Kalemler(SalonYap(10), Gumus, ekstra, 200, cumartesi.AddDays(2)).Sum(x => x.Tutar));
    }

    [Theory]
    [InlineData(250_000, "İndirim")]
    [InlineData(300_000, "Ek hizmet farkı")]
    public void Teklif_farki_satir_olarak_gorunur(int son, string satir)
    {
        var k = FiyatHesabi.TutaraEsitle(FiyatHesabi.Kalemler(SalonYap(), Gumus, [], 250, Bugun), son);
        Assert.Equal(son, k.Sum(x => x.Tutar));
        Assert.Equal(satir, k[^1].Ad);
    }

    [Fact]
    public void Uzak_dugunde_dort_taksit_20_30_30_20()
    {
        var plan = OdemePlani.Olustur(450_000, 20, Bugun, Bugun.AddDays(3), new(2027, 12, 11));
        Assert.Equal([90_000m, 135_000m, 135_000m, 90_000m], plan.Select(t => t.Tutar));
        Assert.Equal(new DateOnly(2027, 6, 11), plan[1].Vade);
        Assert.Equal(new DateOnly(2027, 12, 4), plan[3].Vade);
    }

    [Fact]
    public void Plan_toplami_her_zaman_tutara_esit_ve_vadeler_sirali()
    {
        foreach (var gun in new[] { 1, 2, 3, 4, 8, 11, 30, 95, 100, 190, 200, 700 })
            foreach (var tutar in new[] { 1m, 99_999.99m, 123_457m, 450_000m })
                foreach (var yuzde in new[] { 0, 20, 33, 100 })
                {
                    var dugun = Bugun.AddDays(gun);
                    var kaporaSon = Bugun.AddDays(3) < dugun ? Bugun.AddDays(3) : dugun.AddDays(-1);
                    var plan = OdemePlani.Olustur(tutar, yuzde, Bugun, kaporaSon, dugun);
                    Assert.Equal(tutar, plan.Sum(t => t.Tutar));
                    Assert.All(plan, t => Assert.True(t.Tutar >= 0 && t.Vade <= dugun && t.Vade >= Bugun, $"{gun} gün, {t.Ad} {t.Vade}"));
                    Assert.Equal(plan.OrderBy(t => t.Vade).Select(t => t.Sira), plan.Select(t => t.Sira));
                }
    }

    [Fact]
    public void Odeme_once_en_eski_taksite_yazilir()
    {
        var plan = OdemePlani.Olustur(450_000, 20, Bugun, Bugun.AddDays(3), new(2027, 12, 11));
        var d = OdemePlani.Dagit(plan, 100_000, new(2027, 6, 12));
        Assert.True(d[0].Bitti);
        Assert.Equal(125_000, d[1].Kalan);
        Assert.True(d[1].Gecikti);
        Assert.False(d[2].Gecikti);
    }

    [Theory]
    [InlineData(31, false, 0)]        // 31 gün ve üstü: tam iade
    [InlineData(30, false, 20_000)]   // %10
    [InlineData(1, false, 20_000)]
    [InlineData(1, true, 0)]          // salon iptal ederse kesinti olmaz
    public void Iptal_kesintisi(int gunKala, bool salonIptal, int beklenen)
    {
        var r = new Rezervasyon { BirinciAd = "A", Toplam = 200_000, KesintiYuzdesi = 10, Tarih = Bugun.AddDays(gunKala) };
        r.Hareketler.Add(new() { Kategori = "x", Tur = HareketTuru.Gelir, Tutar = 40_000 });
        Assert.Equal(beklenen, IptalHesabi.Kesinti(r, Bugun, salonIptal));
    }

    [Fact]
    public void Kesinti_odenen_paradan_cok_olamaz()
    {
        var r = new Rezervasyon { BirinciAd = "A", Toplam = 200_000, KesintiYuzdesi = 10, Tarih = Bugun.AddDays(5) };
        Assert.Equal(0, IptalHesabi.Kesinti(r, Bugun, false));
        r.Hareketler.Add(new() { Kategori = "x", Tur = HareketTuru.Gelir, Tutar = 5_000 });
        Assert.Equal(5_000, IptalHesabi.Kesinti(r, Bugun, false));
    }

    [Theory]
    [InlineData("1.250,50", 1250.50)]
    [InlineData("1250.50", 1250.50)]
    [InlineData("1.250", 1250)]
    [InlineData("₺12.500", 12500)]
    [InlineData("1.250.000", 1250000)]
    [InlineData("750", 750)]
    public void Para_yazimlari(string metin, double beklenen)
    {
        Assert.True(ParaBinder.Oku(metin, out var t));
        Assert.Equal((decimal)beklenen, t);
    }

    [Theory]
    [InlineData("abc")]
    [InlineData("")]
    [InlineData("1e5")]
    [InlineData("99999999999999")]
    public void Bozuk_para_reddedilir(string metin) => Assert.False(ParaBinder.Oku(metin, out _));

    [Fact]
    public void Slug_turkce_harfleri_cevirir() => Assert.Equal("isikli-cinar-kosku", Uzantilar.Slug("Işıklı Çınar Köşkü!"));

    [Fact]
    public void Gece_yarisindan_sonraki_adim_sonda_kalir()
    {
        AkisAdimi[] a = [new() { Baslik = "Kapanış", Saat = new(0, 30) }, new() { Baslik = "Pasta", Saat = new(22, 0) }];
        Assert.Equal("Kapanış", a.OrderBy(x => x.SiraDakikasi).Last().Baslik);
    }
}
