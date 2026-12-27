using Kurdele.Web.Altyapi;
using Kurdele.Web.Modeller;
using Kurdele.Web.Servisler;
using Kurdele.Web.Veri;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Kurdele.Tests;

/// <summary>Zamanı elle ilerletebildiğimiz saat.</summary>
public class SahteSaat(DateTimeOffset simdi) : TimeProvider
{
    public DateTimeOffset An { get; set; } = simdi;
    public override DateTimeOffset GetUtcNow() => An;
}

/// <summary>Talepten düğün sonrasına kadar bütün yol, bellekteki gerçek bir SQLite üzerinde.</summary>
public sealed class AkisTestleri : IDisposable
{
    private readonly SqliteConnection _bag = new("Data Source=:memory:;Foreign Keys=True");
    private readonly SahteSaat _saat = new(new DateTimeOffset(2027, 1, 4, 9, 0, 0, TimeSpan.Zero));
    private readonly KurdeleDb _db;
    private readonly RezervasyonServisi _servis;
    private readonly TakvimServisi _takvim;
    private readonly Salon _salon;
    private readonly Kullanici _cift, _cift2;
    private static readonly DateOnly Gun = new(2027, 6, 5);

    public AkisTestleri()
    {
        _bag.Open();
        _db = new KurdeleDb(new DbContextOptionsBuilder<KurdeleDb>().UseSqlite(_bag).Options);
        _db.Database.Migrate();                       // göç dosyaları da böylece denenmiş olur
        _takvim = new(_db, _saat);
        _servis = new(_db, _takvim, new(_db, _saat), _saat);
        Kullanici K(string ad, Rol r) => new() { AdSoyad = ad, Eposta = $"{ad}@t.test", Rol = r };
        _cift = K("cift", Rol.Cift); _cift2 = K("cift2", Rol.Cift);
        _salon = new() { Sahip = K("sahip", Rol.Salon), Ad = "Test Salon", Slug = "test", Il = "İzmir", Ilce = "Konak", EnAzKisi = 50, Kapasite = 400, Durum = SalonDurumu.Yayinda,
            Paketler = [new() { Ad = "Yemekli", KisiBasi = 1000 }] };
        _db.AddRange(_cift, _cift2, _salon);
        _db.SaveChanges();
    }
    public void Dispose() { _db.Dispose(); _bag.Dispose(); }

    private Task<Talep> Iste(Kullanici k, DateOnly? gun = null, int kisi = 200) =>
        _servis.TalepAc(k.Id, _salon.Id, Organizasyon.Dugun, gun ?? Gun, Seans.Aksam, kisi, _salon.Paketler[0].Id, [], "");
    private async Task<Rezervasyon> Tut(Kullanici k, DateOnly? gun = null)
    {
        var t = await Iste(k, gun);
        await _servis.TeklifVer(_salon.Id, t.Id, 180_000, "", 7);
        return await _servis.TeklifiKabulEt(k.Id, t.Id, "Ada Ak", "Can Er");
    }
    private Task<bool> Ode(Rezervasyon r, decimal t) => _servis.OdemeAl(_salon.Id, r.Id, t, OdemeYontemi.Nakit, _saat.Bugun(), "");
    private static async Task<string> Hata(Func<Task> is_) => (await Assert.ThrowsAsync<KuralHatasi>(is_)).Message;

    [Fact]
    public async Task Kapora_tamamlaninca_tarih_kesinlesir()
    {
        var r = await Tut(_cift);
        Assert.Equal(180_000, r.Kalemler.Sum(k => k.Tutar));          // 200.000 liste, 20.000 indirim satırı
        Assert.Equal(RezervasyonDurumu.Opsiyon, r.Durum);
        Assert.False(await Ode(r, 10_000));
        Assert.True(await Ode(r, 26_000));                             // %20 = 36.000
        Assert.Equal(RezervasyonDurumu.Kesin, r.Durum);
        Assert.Contains("Kalan borç", await Hata(() => Ode(r, 144_001)));
        await Ode(r, 144_000);
        Assert.Equal(0, r.Kalan);
    }

    [Fact]
    public async Task Ayni_gun_iki_dugun_olmaz()
    {
        var t2 = await Iste(_cift2);
        await _servis.TeklifVer(_salon.Id, t2.Id, 150_000, "", 7);
        await Tut(_cift);
        Assert.Equal(TalepDurumu.TarihDoldu, t2.Durum);
        await Hata(() => _servis.TeklifiKabulEt(_cift2.Id, t2.Id, "A B", "C D"));
        Assert.Contains("dolu", await Hata(() => Iste(_cift2)));
        Assert.True(await _takvim.BosMu(_salon.Id, Gun, Seans.Gunduz));
        // Uygulama kontrolü atlansa bile veritabanı ikinci kaydı kabul etmez.
        _db.Rezervasyonlar.Add(new() { SalonId = _salon.Id, BirinciAd = "X", Tarih = Gun, Seans = Seans.Aksam });
        await Assert.ThrowsAsync<DbUpdateException>(() => _db.SaveChangesAsync());
    }

    [Fact]
    public async Task Kapora_gelmezse_tarih_bosa_cikar()
    {
        var r = await Tut(_cift);
        _saat.An = _saat.An.AddDays(3);
        Assert.False(await _takvim.BosMu(_salon.Id, Gun, Seans.Aksam)); // son gün hâlâ onun
        _saat.An = _saat.An.AddDays(1);
        Assert.True(await _takvim.BosMu(_salon.Id, Gun, Seans.Aksam));
        Assert.Equal(RezervasyonDurumu.SuresiDoldu, r.Durum);
    }

    [Fact]
    public async Task Eksik_kapora_sure_dolunca_iade_edilecek_gorunur()
    {
        var r = await Tut(_cift);
        await Ode(r, 10_000);
        _saat.An = _saat.An.AddDays(4);
        await _takvim.SuresiDolanlariKapat();
        Assert.Equal(10_000, r.IadeEdilecek);
        await _servis.IadeKaydet(_salon.Id, r.Id, OdemeYontemi.Nakit);
        Assert.Equal(0, r.IadeEdilecek);
    }

    [Fact]
    public async Task Gec_iptal_kesintisi_gun_yeniden_satilinca_kalkar()
    {
        var gun = _saat.Bugun().AddDays(20);
        var r = await Tut(_cift, gun);
        await Ode(r, 36_000);
        await _servis.Iptal(r, salonIptalEtti: false, "");
        Assert.Equal(18_000, r.IptalKesintisi);
        await _servis.IadeKaydet(_salon.Id, r.Id, OdemeYontemi.Havale);
        Assert.Equal(0, r.IadeEdilecek);
        await Hata(() => _servis.IadeKaydet(_salon.Id, r.Id, OdemeYontemi.Havale));

        var yeni = await Tut(_cift2, gun);
        Assert.Equal(18_000, r.IptalKesintisi);                        // kapora gelmeden satılmış sayılmaz
        await Ode(yeni, 36_000);
        Assert.Equal(18_000, r.IadeEdilecek);
    }

    [Fact]
    public async Task Erteleme_vadeleri_kaydirir_dolu_gune_gitmez()
    {
        var r = await Tut(_cift);
        await Ode(r, 36_000);
        var vade = r.Taksitler.Single(t => t.Ad == "Son ödeme").Vade;
        var dolu = Gun.AddDays(7);
        await Tut(_cift2, dolu);
        await Hata(() => _servis.Ertele(r, dolu, Seans.Aksam));
        await _servis.Ertele(r, Gun.AddDays(14), Seans.Aksam);
        Assert.Equal(vade.AddDays(14), r.Taksitler.Single(t => t.Ad == "Son ödeme").Vade);
        Assert.True(await _takvim.BosMu(_salon.Id, Gun, Seans.Aksam));
    }

    [Fact]
    public async Task Odeme_silinince_kapora_eksikse_kesinlik_kalkar()
    {
        var r = await Tut(_cift);
        await Ode(r, 36_000);
        await _servis.HareketSil(_salon.Id, r.Hareketler.Single().Id);
        Assert.Equal(RezervasyonDurumu.Opsiyon, r.Durum);
        Assert.Equal(0, r.Odenen);
    }

    [Fact]
    public async Task Suresi_dolan_teklif_ve_erken_tamamlama_reddedilir()
    {
        var t = await Iste(_cift);
        await _servis.TeklifVer(_salon.Id, t.Id, 180_000, "", 2);
        _saat.An = _saat.An.AddDays(3);
        Assert.Contains("süresi dolmuş", await Hata(() => _servis.TeklifiKabulEt(_cift.Id, t.Id, "A B", "C D")));
        var r = await Tut(_cift2, Gun.AddDays(1));
        await Ode(r, 36_000);
        await Hata(() => _servis.Tamamla(r));
        _saat.An = _saat.An.AddDays(160);
        await _servis.Tamamla(r);
        Assert.Equal(RezervasyonDurumu.Tamamlandi, r.Durum);
    }

    [Fact]
    public async Task Baska_salon_odeme_isleyemez_ve_kapasite_disi_talep_acilmaz()
    {
        var r = await Tut(_cift);
        await Hata(() => _servis.OdemeAl(_salon.Id + 1, r.Id, 100, OdemeYontemi.Nakit, _saat.Bugun(), ""));
        await Hata(() => Iste(_cift2, Gun.AddDays(3), 401));
        await Hata(() => Iste(_cift2, _saat.Bugun()));
    }

    [Theory]
    [InlineData(1)] [InlineData(12)] [InlineData(24)] [InlineData(40)] [InlineData(60)] [InlineData(90)]
    public void Masalar_piste_binmez_birbirine_girmez(int adet)
    {
        var m = MasaDizici.Diz(adet, 10).Where(x => x.Tur != MasaTuru.Gelin).ToList();
        Assert.Equal(adet, m.Count);
        Assert.DoesNotContain(m, x => x.X is > 350 and < 650 && x.Y < 410);
        foreach (var a in m) Assert.DoesNotContain(m, b => a != b && Math.Abs(a.X - b.X) + Math.Abs(a.Y - b.Y) < 70);
    }
}
