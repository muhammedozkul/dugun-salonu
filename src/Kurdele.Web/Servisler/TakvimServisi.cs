using Kurdele.Web.Altyapi;
using Kurdele.Web.Modeller;
using Kurdele.Web.Veri;
using Microsoft.EntityFrameworkCore;

namespace Kurdele.Web.Servisler;

public enum SeansHali { Bos, Opsiyon, Dolu, Kapali }

public record SeansBilgisi(SeansHali Hal, Rezervasyon? Rezervasyon = null, KapaliGun? Kapali = null);
public record TakvimGunu(DateOnly Tarih, bool Gecmis, SeansBilgisi Gunduz, SeansBilgisi Aksam)
{
    public SeansBilgisi this[Seans s] => s == Seans.Gunduz ? Gunduz : Aksam;
}
public record TakvimAyi(DateOnly Ay, List<TakvimGunu> Gunler)
{
    /// <summary>Pazartesi ile başlayan takvimde ayın ilk gününden önceki boş kutu sayısı.</summary>
    public int BasBosluk => ((int)Ay.DayOfWeek + 6) % 7;
}

public class TakvimServisi(KurdeleDb db, TimeProvider saat)
{
    /// <summary>Kaporası zamanında gelmeyen tarihleri boşa çıkarır. Her müsaitlik sorusundan önce çalışır.</summary>
    public async Task SuresiDolanlariKapat()
    {
        var bugun = saat.Bugun();
        var dolanlar = await db.Rezervasyonlar.Include(r => r.Salon)
            .Where(r => r.Durum == RezervasyonDurumu.Opsiyon && r.OpsiyonSon < bugun).ToListAsync();
        if (dolanlar.Count == 0) return;
        foreach (var r in dolanlar)
        {
            r.Durum = RezervasyonDurumu.SuresiDoldu;
            foreach (var alici in new[] { r.CiftId, r.Salon!.SahipId })
                if (alici is { } id)
                    db.Bildirimler.Add(new()
                    {
                        KullaniciId = id, Zaman = saat.Simdi(),
                        Metin = $"{r.Salon.Ad}, {r.Tarih.Orta()}: kapora süresi doldu, tarih yeniden boşa çıktı.",
                        Bag = $"/dugun/{r.Id}"
                    });
        }
        await db.SaveChangesAsync();
    }

    public async Task<bool> BosMu(int salonId, DateOnly tarih, Seans seans, int? haricRezervasyon = null)
    {
        await SuresiDolanlariKapat();
        return !await db.Rezervasyonlar.AnyAsync(r => r.SalonId == salonId && r.Tarih == tarih && r.Seans == seans
                    && r.Id != haricRezervasyon
                    && (r.Durum == RezervasyonDurumu.Opsiyon || r.Durum == RezervasyonDurumu.Kesin || r.Durum == RezervasyonDurumu.Tamamlandi))
            && !await db.KapaliGunler.AnyAsync(k => k.SalonId == salonId && k.Tarih == tarih && k.Seans == seans);
    }

    public async Task<TakvimAyi> Ay(int salonId, DateOnly ay)
    {
        await SuresiDolanlariKapat();
        ay = ay.AyBasi();
        var son = ay.AddMonths(1);
        var bugun = saat.Bugun();
        var rez = await db.Rezervasyonlar.AsNoTracking()
            .Where(r => r.SalonId == salonId && r.Tarih >= ay && r.Tarih < son).ToListAsync();
        var kapali = await db.KapaliGunler.AsNoTracking()
            .Where(k => k.SalonId == salonId && k.Tarih >= ay && k.Tarih < son).ToListAsync();

        SeansBilgisi Bak(DateOnly gun, Seans s)
        {
            var r = rez.FirstOrDefault(x => x.Tarih == gun && x.Seans == s && x.Gecerli);
            if (r != null) return new(r.Durum == RezervasyonDurumu.Opsiyon ? SeansHali.Opsiyon : SeansHali.Dolu, r);
            var k = kapali.FirstOrDefault(x => x.Tarih == gun && x.Seans == s);
            return k != null ? new(SeansHali.Kapali, Kapali: k) : new(SeansHali.Bos);
        }

        var gunler = Enumerable.Range(0, son.DayNumber - ay.DayNumber).Select(i => ay.AddDays(i))
            .Select(g => new TakvimGunu(g, g <= bugun, Bak(g, Seans.Gunduz), Bak(g, Seans.Aksam))).ToList();
        return new(ay, gunler);
    }

    /// <summary>Karşılamadaki kurdelede asılı altınlar: yaklaşan cumartesiler ve o akşam boş salon sayısı.</summary>
    public async Task<List<(DateOnly Tarih, int Bos)>> YakinCumartesiler(int adet, int enAzGunSonra = 30)
    {
        await SuresiDolanlariKapat();
        var ilk = saat.Bugun().AddDays(enAzGunSonra);
        while (ilk.DayOfWeek != DayOfWeek.Saturday) ilk = ilk.AddDays(1);
        var gunler = Enumerable.Range(0, adet).Select(i => ilk.AddDays(i * 7)).ToList();
        var toplam = await db.Salonlar.CountAsync(s => s.Durum == SalonDurumu.Yayinda);
        var dolu = await db.Rezervasyonlar
            .Where(r => gunler.Contains(r.Tarih) && r.Seans == Seans.Aksam && r.Salon!.Durum == SalonDurumu.Yayinda
                && (r.Durum == RezervasyonDurumu.Opsiyon || r.Durum == RezervasyonDurumu.Kesin))
            .Select(r => new { r.Tarih, r.SalonId }).ToListAsync();
        var kapali = await db.KapaliGunler
            .Where(k => gunler.Contains(k.Tarih) && k.Seans == Seans.Aksam
                && db.Salonlar.Any(s => s.Id == k.SalonId && s.Durum == SalonDurumu.Yayinda))
            .Select(k => new { k.Tarih, k.SalonId }).ToListAsync();
        var mesgul = dolu.Concat(kapali).Distinct().ToLookup(x => x.Tarih);
        return gunler.Select(g => (g, toplam - mesgul[g].Count())).ToList();
    }
}
