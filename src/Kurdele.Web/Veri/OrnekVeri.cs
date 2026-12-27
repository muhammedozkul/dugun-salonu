using Kurdele.Web.Altyapi;
using Kurdele.Web.Modeller;
using Kurdele.Web.Servisler;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Kurdele.Web.Veri;

/// <summary>
/// Boş veritabanını denemelik kayıtlarla doldurur. Salonlar, kişiler ve yorumlar kurgudur.
/// Gerçek kullanımda appsettings.json içindeki "OrnekVeri" değerini false yap.
/// </summary>
public static class OrnekVeri
{
    public const string Sifre = "deneme1234";        // yalnız örnek hesaplar için

    private record S(string Ad, SalonTuru Tur, string Il, string Ilce, int EnAz, int Kapasite, decimal Kisi, decimal Sabit, int Fark, Olanak O, string Aciklama);

    private const Olanak Ic = Olanak.KapaliAlan | Olanak.Klima | Olanak.Sahne | Olanak.GelinOdasi;
    private const Olanak Dis = Olanak.AcikAlan | Olanak.Otopark | Olanak.GelinOdasi;

    private static readonly S[] Salonlar =
    [
        new("Işıltı Balo Salonu", SalonTuru.BaloSalonu, "İzmir", "Bornova", 150, 600, 1150, 60_000, 15, Ic | Olanak.Otopark | Olanak.EngelliErisimi,
            "Kolonsuz, yüksek tavanlı salon. Pist ortada, masalar pisti çevreliyor; sahneyi her masadan görürsünüz.\nMenü tadımı ücretsiz, hafta içi akşamları yapılıyor."),
        new("Zeytinaltı Kır Bahçesi", SalonTuru.KirBahcesi, "İzmir", "Urla", 80, 350, 1650, 85_000, 20, Dis | Olanak.YagmurPlani | Olanak.DisaridanYemek,
            "Yüz yıllık zeytinlerin altında çim alan. Nikâh masası ağaçların arasına, yemek masaları taş avluya kuruluyor.\nYağmur ihtimaline karşı kapalı taş bina aynı gün hazır tutuluyor."),
        new("Mavi İskele", SalonTuru.SahilMekani, "İzmir", "Çeşme", 60, 250, 2400, 120_000, 20, Dis | Olanak.DenizManzarasi,
            "Denize uzanan ahşap iskelede nikâh, kumsalın hemen arkasında yemek. Gün batımı saatine göre akış birlikte planlanıyor."),
        new("Taşhan Konağı", SalonTuru.TarihiKonak, "Kütahya", "Merkez", 70, 300, 980, 45_000, 10, Ic | Olanak.AcikAlan,
            "Restore edilmiş iki katlı konak. Avluda karşılama, üst kat salonda yemek. Çini süslemeli gelin odası var."),
        new("Yedigün Düğün Sarayı", SalonTuru.BaloSalonu, "Kütahya", "Merkez", 200, 900, 720, 40_000, 10, Ic | Olanak.Otopark | Olanak.EngelliErisimi,
            "Kalabalık düğünler için geniş salon. 900 kişiye kadar oturma düzeni, iki ayrı servis mutfağı."),
        new("Kubbealtı Köşkü", SalonTuru.TarihiKonak, "İstanbul", "Üsküdar", 50, 220, 2900, 150_000, 20, Ic | Olanak.AcikAlan,
            "Bahçesinde ıhlamur ağaçları olan köşk. Küçük ve özenli davetler için."),
        new("Lodos Davet Teknesi", SalonTuru.DavetTeknesi, "İstanbul", "Beşiktaş", 40, 180, 3200, 180_000, 25, Olanak.AcikAlan | Olanak.KapaliAlan | Olanak.DenizManzarasi | Olanak.Sahne,
            "Boğaz'da dört saatlik tur. Alt güverte yemek, üst güverte nikâh ve dans."),
        new("Yıldız Teras", SalonTuru.Teras, "İstanbul", "Ataşehir", 80, 280, 2100, 95_000, 15, Olanak.AcikAlan | Olanak.Klima | Olanak.Otopark | Olanak.EngelliErisimi | Olanak.YagmurPlani,
            "Yirminci katta, açılır kapanır tavanlı teras. Şehir ışıkları arka planınız olur."),
        new("Gelincik Bahçe", SalonTuru.KirBahcesi, "Ankara", "Gölbaşı", 100, 500, 1250, 70_000, 15, Dis | Olanak.YagmurPlani | Olanak.EngelliErisimi,
            "Göl kıyısına on dakika. İki ayrı çim alan var; aynı gün yalnız bir düğün alınıyor."),
        new("Başkent Kristal", SalonTuru.BaloSalonu, "Ankara", "Çankaya", 150, 700, 1050, 55_000, 12, Ic | Olanak.Otopark | Olanak.EngelliErisimi,
            "Avizeli ana salon ve ayrı kokteyl alanı. Metroya yürüyerek beş dakika."),
        new("İpekhan Avlusu", SalonTuru.TarihiKonak, "Bursa", "Osmangazi", 80, 320, 1450, 65_000, 15, Olanak.AcikAlan | Olanak.KapaliAlan | Olanak.Sahne | Olanak.GelinOdasi,
            "Eski bir ipek hanının revaklı avlusu. Akşamları revaklar mumlarla aydınlatılıyor."),
        new("Martı Teras", SalonTuru.Teras, "Antalya", "Konyaaltı", 60, 240, 1900, 90_000, 18, Olanak.AcikAlan | Olanak.DenizManzarasi | Olanak.Otopark,
            "Falezlerin üstünde, denize bakan teras. Nikâh gün batımında, yemek yıldızların altında.")
    ];

    private static readonly string[] Kadin = ["Elif", "Zeynep", "Merve", "Büşra", "Ayşe", "Derya", "Gizem", "İrem", "Selin", "Ceren", "Nazlı", "Esra", "Pınar", "Sude", "Melis"];
    private static readonly string[] Erkek = ["Emre", "Burak", "Mert", "Oğuz", "Kaan", "Serkan", "Yusuf", "Onur", "Barış", "Tolga", "Umut", "Furkan", "Eren", "Çağrı", "Deniz"];
    private static readonly string[] Soyad = ["Yılmaz", "Kaya", "Demir", "Çelik", "Şahin", "Aydın", "Öztürk", "Arslan", "Doğan", "Koç", "Polat", "Güneş", "Işık", "Tekin", "Ünal"];

    public static async Task Yukle(KurdeleDb db, IPasswordHasher<Kullanici> ozet, TimeProvider saat)
    {
        if (await db.Kullanicilar.AnyAsync()) return;
        var bugun = saat.Bugun();
        var simdi = saat.Simdi();
        var zar = new Random(1907);                  // sabit tohum: her kurulumda aynı veri

        Kullanici Kisi(string ad, string eposta, Rol rol)
        {
            var k = new Kullanici { AdSoyad = ad, Eposta = eposta, Rol = rol, Telefon = $"0555 000 {zar.Next(10, 99)} {zar.Next(10, 99)}", Olusturuldu = simdi };
            k.SifreOzeti = ozet.HashPassword(k, Sifre);
            db.Kullanicilar.Add(k);
            return k;
        }
        Kisi("Platform Yönetimi", "yonetim@kurdele.test", Rol.Yonetici);
        var cift = Kisi("Elif Yılmaz", "cift@kurdele.test", Rol.Cift);
        var cift2 = Kisi("Selin Aydın", "selin@kurdele.test", Rol.Cift);

        // ---- Salonlar ----
        var salonlar = new List<Salon>();
        for (var i = 0; i < Salonlar.Length; i++)
        {
            var b = Salonlar[i];
            var slug = Uzantilar.Slug(b.Ad);
            var sahip = Kisi($"{Erkek[i]} {Soyad[i]}", i == 0 ? "salon@kurdele.test" : $"{slug}@kurdele.test", Rol.Salon);
            var altin = Math.Round(b.Kisi * 1.45m / 50) * 50;
            var salon = new Salon
            {
                Sahip = sahip, Ad = b.Ad, Slug = slug, Tur = b.Tur, Il = b.Il, Ilce = b.Ilce, Aciklama = b.Aciklama,
                Adres = $"Örnek Mahallesi, Davet Sokak No: {i + 3}, {b.Ilce} / {b.Il}", Unvan = $"{b.Ad} Organizasyon Ltd. Şti. (örnek)", VergiNo = "0000000000",
                EnAzKisi = b.EnAz, Kapasite = b.Kapasite, Olanaklar = b.O, HaftaSonuFarki = b.Fark, KaporaYuzdesi = 20, KesintiYuzdesi = 10,
                Durum = SalonDurumu.Yayinda, SahneNo = i % 3 + 1,
                Paketler =
                [
                    new() { Ad = "Kokteyl", KisiBasi = Math.Round(b.Kisi * 0.62m / 10) * 10, SabitUcret = b.Sabit, Icerik = "Kanepe ve soğuk atıştırmalık\nLimonata ve meşrubat\nÜç katlı düğün pastası\nStandart masa süsleme" },
                    new() { Ad = "Yemekli", KisiBasi = b.Kisi, SabitUcret = b.Sabit, Icerik = "Düğün çorbası, ara sıcak, ana yemek, tatlı\nSınırsız meşrubat\nÜç katlı düğün pastası\nCanlı çiçekli masa süsleme\nDJ, ses ve ışık" },
                    new() { Ad = "Altın", KisiBasi = altin, SabitUcret = b.Sabit, Icerik = "Serpme meze ve seçmeli ana yemek\nSınırsız meşrubat ve kahve köşesi\nBeş katlı düğün pastası\nÖzel tasarım sahne ve giriş yolu\nDJ, canlı müzik, ses ve ışık\nGelin arabası süslemesi" }
                ],
                Ekstralar =
                [
                    new() { Ad = "Canlı müzik (3 kişilik ekip)", Fiyat = 35_000 }, new() { Ad = "Davul zurna", Fiyat = 9_000 },
                    new() { Ad = "Fotoğraf ve video çekimi", Fiyat = 28_000 }, new() { Ad = "Çikolata ve şeker köşesi", Fiyat = 60, KisiBasiMi = true },
                    new() { Ad = "Vale", Fiyat = 7_500 }
                ]
            };
            salonlar.Add(salon);
        }
        db.Salonlar.AddRange(salonlar);

        // Yönetimin onaylayacağı yeni bir başvuru
        db.Salonlar.Add(new()
        {
            Sahip = Kisi("Nermin Uçar", "basvuru@kurdele.test", Rol.Salon), Ad = "Papatya Kır Evi", Slug = "papatya-kir-evi", Tur = SalonTuru.KirBahcesi, Il = "Manisa", Ilce = "Turgutlu",
            Adres = "Örnek Köyü yolu 2. km", Aciklama = "Ailece işlettiğimiz küçük kır evi.", EnAzKisi = 40, Kapasite = 160, Olanaklar = Dis, Durum = SalonDurumu.OnayBekliyor, SahneNo = 2,
            Paketler = [new() { Ad = "Kahvaltılı nikâh", KisiBasi = 750, SabitUcret = 20_000, Icerik = "Serpme kahvaltı\nNikâh masası süsleme" }]
        });
        await db.SaveChangesAsync();

        // ---- Rezervasyonlar ----
        Rezervasyon Rez(Salon s, DateOnly tarih, Seans seans, string ad1, string ad2, int kisi, int paketNo, DateOnly kayit)
        {
            var p = s.Paketler[paketNo];
            var ekstra = s.Ekstralar.Where((_, n) => zar.Next(3) == 0 && n < 4).ToList();
            var kalem = FiyatHesabi.Kalemler(s, p, ekstra, kisi, tarih);
            var toplam = kalem.Sum(k => k.Tutar);
            var kaporaSon = kayit.AddDays(3) < tarih ? kayit.AddDays(3) : tarih.AddDays(-1);
            var r = new Rezervasyon
            {
                Salon = s, BirinciAd = ad1, IkinciAd = ad2, Telefon = $"0555 000 {zar.Next(10, 99)} {zar.Next(10, 99)}", Tur = zar.Next(7) switch { 0 => Organizasyon.Nisan, 1 => Organizasyon.Kina, _ => Organizasyon.Dugun },
                Tarih = tarih, Seans = seans, KisiSayisi = kisi, PaketAdi = p.Ad, PaketIcerigi = p.Icerik, Kalemler = kalem, Toplam = toplam, KesintiYuzdesi = s.KesintiYuzdesi,
                Durum = tarih < bugun ? RezervasyonDurumu.Tamamlandi : RezervasyonDurumu.Kesin, SozlesmeTarihi = kayit, Olusturuldu = kayit.ToDateTime(new(14, 20)),
                Taksitler = OdemePlani.Olustur(toplam, s.KaporaYuzdesi, kayit, kaporaSon, tarih)
            };
            r.Akis = AkisSablonu.Olustur(r.Tur, seans);
            foreach (var t in r.Taksitler.Where(t => t.Sira == 1 || t.Vade <= bugun))
            {
                if (t.Sira > 1 && tarih > bugun && zar.Next(5) == 0) break;   // birkaç gecikmiş taksit olsun
                var gun = t.Sira == 1 ? kayit : t.Vade;
                r.Hareketler.Add(new() { SalonId = s.Id, Tur = HareketTuru.Gelir, Kategori = "Düğün ödemesi", Tutar = t.Tutar, Tarih = gun < bugun ? gun : bugun, Yontem = (OdemeYontemi)zar.Next(3), Aciklama = t.Ad });
            }
            db.Rezervasyonlar.Add(r);
            return r;
        }
        string Bir(string[] d) => d[zar.Next(d.Length)];

        string[] yorumlar =
        [
            "Masalar tam planladığımız gibi kurulmuştu, ekip bizi hiç yormadı.", "Yemekler sıcak geldi, davetliler hâlâ anlatıyor. Otopark biraz sıkışıktı.",
            "Pist geniş, ses düzeni temizdi. Halay bitmedi!", "Girişte küçük bir bekleme oldu ama akşamın geri kalanı kusursuzdu.",
            "Tadım gününden itibaren her soruma aynı gün cevap verdiler.", "Fotoğraflar harika çıktı, ışıklandırma için ayrıca teşekkürler."
        ];
        foreach (var (s, si) in salonlar.Select((s, i) => (s, i)))
        {
            var dolu = new HashSet<(DateOnly, Seans)>();
            var hedef = si == 0 ? 34 : 9 + zar.Next(8);
            for (var n = 0; n < hedef; n++)
            {
                // Önce geçmiş (son 11 ay), sonra gelecek; hafta sonları daha dolu.
                var gecmis = n < hedef / 3;
                var tarih = gecmis ? bugun.AddDays(-zar.Next(8, 330)) : bugun.AddDays(zar.Next(si == 0 ? 6 : 12, 320));
                if (zar.Next(4) != 0) while (!tarih.HaftaSonu()) tarih = tarih.AddDays(1);
                if (gecmis && tarih >= bugun) continue;
                var seans = zar.Next(4) == 0 ? Seans.Gunduz : Seans.Aksam;
                if (!dolu.Add((tarih, seans))) continue;
                var kayit = tarih.AddDays(-zar.Next(60, 240));
                if (kayit > bugun) kayit = bugun.AddDays(-zar.Next(1, 25));
                var r = Rez(s, tarih, seans, $"{Bir(Kadin)} {Bir(Soyad)}", $"{Bir(Erkek)} {Bir(Soyad)}",
                    Math.Clamp(zar.Next(s.Kapasite / 4, s.Kapasite) / 10 * 10, s.EnAzKisi, s.Kapasite), zar.Next(3), kayit);
                if (r.Durum == RezervasyonDurumu.Tamamlandi && zar.Next(3) != 0)
                    r.Yorum = new() { SalonId = s.Id, Yazan = $"{r.BirinciAd.Split(' ')[0]} & {r.IkinciAd.Split(' ')[0]}", Puan = zar.Next(6) == 0 ? 3 : zar.Next(4, 6), Metin = Bir(yorumlar), Zaman = tarih.AddDays(4).ToDateTime(new(12, 0)) };
            }
            s.KapaliGunler.Add(new() { Tarih = bugun.AddDays(40 + si), Seans = Seans.Aksam, Neden = "Bakım" });
        }

        // ---- Örnek çiftin düğünü: Işıltı Balo Salonu, baharda bir cumartesi akşamı ----
        var ana = salonlar[0];
        var gunu = bugun.AddDays(125);
        while (gunu.DayOfWeek != DayOfWeek.Saturday) gunu = gunu.AddDays(1);
        foreach (var c in db.Rezervasyonlar.Local.Where(r => r.Salon == ana && r.Tarih == gunu && r.Seans == Seans.Aksam).ToList()) db.Rezervasyonlar.Remove(c);
        var dugun = Rez(ana, gunu, Seans.Aksam, "Elif Yılmaz", "Emre Kaya", 240, 1, bugun.AddDays(-20));
        dugun.Tur = Organizasyon.Dugun;
        dugun.Akis = AkisSablonu.Olustur(Organizasyon.Dugun, Seans.Aksam);
        dugun.Cift = cift;
        dugun.Eposta = cift.Eposta;
        dugun.Telefon = cift.Telefon;
        dugun.SalonNotu = "Gelinin dedesi için rampaya yakın masa ayrılacak.";
        dugun.Masalar.AddRange(MasaDizici.Diz(12, 10));
        string[] aile = ["Yılmaz ailesi", "Kaya ailesi", "Şükrü Yılmaz", "Hatice Teyze", "Demir ailesi", "Okul arkadaşları", "Oğuz ve Pınar", "Çelik ailesi", "Nurten Hala", "Emre'nin iş arkadaşları",
            "Aydın ailesi", "Komşular", "Kuzen Tolga", "Işık ailesi", "Mahmut Amca", "Polat ailesi", "Selin ve Barış", "Koç ailesi", "Fatma Nine", "Askerlik arkadaşları", "Doğan ailesi", "Zeynep Öğretmen", "Ünal ailesi", "Halı saha ekibi"];
        int[] kisiler = [5, 6, 2, 3, 4, 8, 2, 5, 3, 7, 4, 6, 2, 4, 3, 5, 2, 4, 2, 6, 5, 1, 4, 8];
        for (var i = 0; i < aile.Length; i++)
        {
            var d = new Davetli { Ad = aile[i], KisiSayisi = kisiler[i], Taraf = (Taraf)(i % 5 == 4 ? 2 : i % 2), Katilim = i % 9 == 7 ? Katilim.Gelmiyor : i % 4 == 3 ? Katilim.Bekliyor : Katilim.Geliyor };
            if (i < 14 && d.Katilim != Katilim.Gelmiyor)
                d.Masa = dugun.Masalar.FirstOrDefault(m => m.Tur != MasaTuru.Gelin && dugun.Davetliler.Where(x => x.Masa == m).Sum(x => x.KisiSayisi) + d.KisiSayisi <= m.Kapasite);
            dugun.Davetliler.Add(d);
        }

        // ---- Personel, giderler ----
        (string, string, decimal)[] ekip = [("Hasan Usta", "Aşçı", 3200), ("Sevgi Er", "Salon şefi", 3000), ("Murat Can", "Garson", 1800), ("Ebru Sarı", "Garson", 1800), ("Kerem Uz", "Garson", 1800), ("DJ Alper", "DJ", 4500), ("İsmail Ak", "Vale", 1700), ("Gül Tan", "Karşılama", 1700)];
        foreach (var (ad, gorev, ucret) in ekip)
            ana.Personel(db, ad, gorev, ucret);
        await db.SaveChangesAsync();
        var personel = await db.Personeller.Where(p => p.SalonId == ana.Id).ToListAsync();
        foreach (var r in db.Rezervasyonlar.Local.Where(r => r.SalonId == ana.Id && r.Tarih > bugun).OrderBy(r => r.Tarih).Take(4))
            foreach (var p in personel.Where(_ => zar.Next(4) != 0))
                r.Gorevliler.Add(new() { PersonelId = p.Id, Yevmiye = p.Yevmiye });
        for (var ay = 0; ay < 12; ay++)
            foreach (var (kat, taban) in new[] { ("Kira", 90_000m), ("Mutfak malzemesi", 240_000m), ("Elektrik, su, gaz", 28_000m), ("Süsleme", 22_000m), ("Personel yevmiyesi", 85_000m) })
            {
                var gun = bugun.AyBasi().AddMonths(-ay).AddDays(zar.Next(0, 26));
                if (gun <= bugun)
                    db.Hareketler.Add(new() { SalonId = ana.Id, Tur = HareketTuru.Gider, Kategori = kat, Tarih = gun, Yontem = OdemeYontemi.Havale, Tutar = kat == "Kira" ? taban : Math.Round(taban * zar.Next(70, 131) / 100 / 100) * 100 });
            }

        // ---- Açık talepler ----
        async Task Talep(Kullanici k, Salon s, int gunSonra, int kisi, int paketNo, string not, decimal? teklif, Organizasyon tur = Organizasyon.Dugun)
        {
            var t = bugun.AddDays(gunSonra);
            while (await db.Rezervasyonlar.AnyAsync(r => r.SalonId == s.Id && r.Tarih == t && r.Seans == Seans.Aksam)) t = t.AddDays(1);
            var tahmin = FiyatHesabi.Kalemler(s, s.Paketler[paketNo], [], kisi, t).Sum(x => x.Tutar);
            db.Talepler.Add(new()
            {
                CiftId = k.Id, SalonId = s.Id, Tur = tur, Tarih = t, Seans = Seans.Aksam, KisiSayisi = kisi, PaketId = s.Paketler[paketNo].Id, Not = not, TahminiTutar = tahmin, Olusturuldu = simdi.AddHours(-gunSonra / 10.0),
                Durum = teklif == null ? TalepDurumu.Bekliyor : TalepDurumu.TeklifVerildi, TeklifTutari = teklif is { } oran ? Math.Round(tahmin * oran / 1000) * 1000 : null,
                TeklifNotu = teklif == null ? "" : "Davul zurna bizden hediye. Tadım için hafta içi bekleriz.", TeklifGecerlilik = teklif == null ? null : bugun.AddDays(7)
            });
        }
        await Talep(cift2, ana, 160, 300, 1, "Pistin yanında çocuk masası olabilir mi?", null);
        await Talep(cift2, salonlar[1], 175, 180, 2, "Nikâh ağaçların altında olsun istiyoruz.", 0.94m);
        await Talep(cift2, salonlar[2], 190, 150, 1, "", null);
        await Talep(cift, salonlar[0], 95, 120, 0, "Kına tepsisi ve sandık sizde var mı?", null, Organizasyon.Kina);

        db.Bildirimler.Add(new() { KullaniciId = cift.Id, Metin = $"Kapora alındı, {gunu.Orta()} artık sizin!", Bag = $"/dugun/{dugun.Id}", Zaman = simdi.AddDays(-20) });
        db.Bildirimler.Add(new() { KullaniciId = ana.SahipId, Metin = "Yeni teklif isteği: 300 kişilik akşam düğünü.", Bag = "/panel/talepler", Zaman = simdi.AddHours(-16) });
        await db.SaveChangesAsync();
    }

    private static void Personel(this Salon s, KurdeleDb db, string ad, string gorev, decimal yevmiye) =>
        db.Personeller.Add(new() { SalonId = s.Id, Ad = ad, Gorev = gorev, Yevmiye = yevmiye, Telefon = "0555 000 00 00" });
}
