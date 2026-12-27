using Kurdele.Web.Altyapi;
using Kurdele.Web.Modeller;

namespace Kurdele.Web.Servisler;

// Buradaki üç sınıf veritabanına dokunmaz: aynı girdiye hep aynı sonucu verir, bu yüzden kolay test edilir.

public static class FiyatHesabi
{
    public static List<RezervasyonKalemi> Kalemler(
        Salon salon, Paket paket, IEnumerable<Ekstra> ekstralar, int kisi, DateOnly tarih)
    {
        var liste = new List<RezervasyonKalemi>();
        void Ekle(string ad, int adet, decimal birim)
        {
            if (birim != 0) liste.Add(new() { Ad = ad, Adet = adet, BirimFiyat = birim, Tutar = adet * birim });
        }

        Ekle($"{paket.Ad} paketi, kişi başı", kisi, paket.KisiBasi);
        Ekle($"{paket.Ad} paketi, salon ücreti", 1, paket.SabitUcret);

        // Hafta sonu farkı yalnız pakete uygulanır, ekstralara değil.
        if (tarih.HaftaSonu() && salon.HaftaSonuFarki > 0)
            Ekle($"Hafta sonu farkı (%{salon.HaftaSonuFarki})", 1,
                Math.Round((kisi * paket.KisiBasi + paket.SabitUcret) * salon.HaftaSonuFarki / 100m, 0, MidpointRounding.AwayFromZero));

        foreach (var e in ekstralar) Ekle(e.Ad, e.KisiBasiMi ? kisi : 1, e.Fiyat);
        return liste;
    }

    /// <summary>Salonun son sözü olan tutar hesaptan farklıysa farkı ayrı bir satırla gösterir; satırların toplamı hep tutar.</summary>
    public static List<RezervasyonKalemi> TutaraEsitle(List<RezervasyonKalemi> kalemler, decimal sonTutar)
    {
        var fark = sonTutar - kalemler.Sum(k => k.Tutar);
        if (fark != 0)
            kalemler.Add(new() { Ad = fark < 0 ? "İndirim" : "Ek hizmet farkı", Adet = 1, BirimFiyat = fark, Tutar = fark });
        return kalemler;
    }
}

public static class OdemePlani
{
    /// <summary>
    /// Kapora hemen; kalan tutar düğünden 6 ay, 3 ay ve 1 hafta önce (3:3:2 oranında).
    /// Düğün yakınsa geçmişte kalan vadeler atlanır, payları kalan taksitlere dağılır.
    /// </summary>
    public static List<Taksit> Olustur(decimal toplam, int kaporaYuzdesi, DateOnly bugun, DateOnly kaporaSon, DateOnly dugun)
    {
        var kapora = Math.Min(toplam, Math.Round(toplam * kaporaYuzdesi / 100m, 0, MidpointRounding.AwayFromZero));
        var plan = new List<Taksit> { new() { Sira = 1, Ad = "Kapora", Vade = kaporaSon, Tutar = kapora } };
        var kalan = toplam - kapora;
        if (kalan <= 0) return plan;

        var sonVade = dugun.AddDays(-7);
        if (sonVade <= kaporaSon) sonVade = dugun > kaporaSon ? dugun.AddDays(-1) : dugun;
        if (sonVade < kaporaSon) sonVade = kaporaSon;

        var adaylar = new List<(DateOnly Vade, int Pay)>();
        foreach (var ay in new[] { 6, 3 })
            if (dugun.AddMonths(-ay) > bugun.AddDays(14)) adaylar.Add((dugun.AddMonths(-ay), 3));
        adaylar.Add((sonVade, 2));

        var toplamPay = adaylar.Sum(a => a.Pay);
        var dagitilan = 0m;
        for (var i = 0; i < adaylar.Count; i++)
        {
            var son = i == adaylar.Count - 1;
            // Son taksit artan kuruşları da alır; plan toplamı her zaman sözleşme tutarına eşit olur.
            var tutar = son ? kalan - dagitilan : Math.Floor(kalan * adaylar[i].Pay / toplamPay);
            dagitilan += tutar;
            plan.Add(new() { Sira = i + 2, Ad = son ? "Son ödeme" : $"{i + 1}. ara ödeme", Vade = adaylar[i].Vade, Tutar = tutar });
        }
        return plan;
    }

    public record Satir(Taksit Taksit, decimal Odenen, bool Gecikti)
    {
        public decimal Kalan => Taksit.Tutar - Odenen;
        public bool Bitti => Kalan <= 0;
    }

    /// <summary>Ödenen para taksitlere sırayla dağıtılır: önce kapora, sonra 1. ara ödeme…</summary>
    public static List<Satir> Dagit(IEnumerable<Taksit> taksitler, decimal odenen, DateOnly bugun)
    {
        var sonuc = new List<Satir>();
        foreach (var t in taksitler.OrderBy(t => t.Sira))
        {
            var buna = Math.Clamp(odenen, 0, t.Tutar);
            odenen -= buna;
            sonuc.Add(new(t, buna, buna < t.Tutar && t.Vade < bugun));
        }
        return sonuc;
    }
}

public static class IptalHesabi
{
    /// <summary>Tüketici derneklerinin aktardığı uygulama: 31 gün ve daha uzun süre kala iptalde tam iade.</summary>
    public const int TamIadeGunu = 31;

    /// <summary>Kesinti ödenen paradan çok olamaz: iptal eden çift borçlu çıkmaz.</summary>
    public static decimal Kesinti(Rezervasyon r, DateOnly bugun, bool salonIptalEtti)
    {
        if (salonIptalEtti || r.Tarih.DayNumber - bugun.DayNumber >= TamIadeGunu) return 0;
        var kesinti = Math.Round(r.Toplam * r.KesintiYuzdesi / 100m, 0, MidpointRounding.AwayFromZero);
        return Math.Min(kesinti, Math.Max(0, r.Odenen));
    }
}
