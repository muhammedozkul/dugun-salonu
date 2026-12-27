using System.ComponentModel.DataAnnotations;

namespace Kurdele.Web.Modeller;

public enum Organizasyon
{
    [Display(Name = "Düğün")] Dugun,
    [Display(Name = "Nişan")] Nisan,
    [Display(Name = "Kına gecesi")] Kina,
    [Display(Name = "Sünnet")] Sunnet,
    [Display(Name = "Nikâh yemeği")] NikahYemegi
}

public enum TalepDurumu
{
    [Display(Name = "Teklif bekleniyor")] Bekliyor,
    [Display(Name = "Teklif geldi")] TeklifVerildi,
    [Display(Name = "Kabul edildi")] KabulEdildi,
    [Display(Name = "Salon reddetti")] Reddedildi,
    [Display(Name = "Vazgeçildi")] Vazgecildi,
    [Display(Name = "Tarih doldu")] TarihDoldu
}

/// <summary>Çiftin salondan istediği teklif ve salonun verdiği cevap.</summary>
public class Talep
{
    public int Id { get; set; }
    public int SalonId { get; set; }
    public Salon? Salon { get; set; }
    public int CiftId { get; set; }
    public Kullanici? Cift { get; set; }

    public Organizasyon Tur { get; set; }
    public DateOnly Tarih { get; set; }
    public Seans Seans { get; set; }
    public int KisiSayisi { get; set; }
    public int PaketId { get; set; }
    public string EkstraIdler { get; set; } = "";    // "3,7" gibi
    public string Not { get; set; } = "";
    public decimal TahminiTutar { get; set; }

    public TalepDurumu Durum { get; set; }
    public decimal? TeklifTutari { get; set; }
    public string TeklifNotu { get; set; } = "";
    public DateOnly? TeklifGecerlilik { get; set; }
    public int? RezervasyonId { get; set; }
    public DateTime Olusturuldu { get; set; }

    public int[] EkstraDizisi => EkstraIdler
        .Split(',', StringSplitOptions.RemoveEmptyEntries).Select(int.Parse).ToArray();
}

public enum RezervasyonDurumu
{
    [Display(Name = "Kapora bekliyor")] Opsiyon,     // tarih geçici olarak tutuluyor
    [Display(Name = "Kesinleşti")] Kesin,
    [Display(Name = "Tamamlandı")] Tamamlandi,
    [Display(Name = "İptal edildi")] Iptal,
    [Display(Name = "Süresi doldu")] SuresiDoldu     // kapora zamanında gelmedi
}

public class Rezervasyon
{
    public int Id { get; set; }
    public int SalonId { get; set; }
    public Salon? Salon { get; set; }
    public int? CiftId { get; set; }                 // kapıdan gelen müşteride boş
    public Kullanici? Cift { get; set; }

    public required string BirinciAd { get; set; }
    public string IkinciAd { get; set; } = "";
    public string Telefon { get; set; } = "";
    public string Eposta { get; set; } = "";
    public Organizasyon Tur { get; set; }
    public DateOnly Tarih { get; set; }
    public Seans Seans { get; set; }
    public int KisiSayisi { get; set; }
    public string PaketAdi { get; set; } = "";
    public string PaketIcerigi { get; set; } = "";   // paket sonradan değişse de sözleşme aynı kalsın

    public decimal Toplam { get; set; }
    public int KesintiYuzdesi { get; set; }
    public RezervasyonDurumu Durum { get; set; }
    public DateOnly? OpsiyonSon { get; set; }
    public DateOnly? SozlesmeTarihi { get; set; }
    public DateOnly? IptalTarihi { get; set; }
    public decimal IptalKesintisi { get; set; }
    public string IptalNedeni { get; set; } = "";
    public string SalonNotu { get; set; } = "";      // yalnız salon görür
    public DateTime Olusturuldu { get; set; }

    public List<RezervasyonKalemi> Kalemler { get; set; } = [];
    public List<Taksit> Taksitler { get; set; } = [];
    public List<KasaHareketi> Hareketler { get; set; } = [];
    public List<Masa> Masalar { get; set; } = [];
    public List<Davetli> Davetliler { get; set; } = [];
    public List<AkisAdimi> Akis { get; set; } = [];
    public List<Gorevlendirme> Gorevliler { get; set; } = [];
    public Yorum? Yorum { get; set; }

    public string Isimler => IkinciAd == "" ? BirinciAd : $"{BirinciAd} & {IkinciAd}";
    public string SozlesmeNo => $"KRD-{Olusturuldu:yyyy}-{Id:0000}";
    public bool Gecerli => Durum is RezervasyonDurumu.Opsiyon or RezervasyonDurumu.Kesin or RezervasyonDurumu.Tamamlandi;
    public bool Duzenlenebilir => Durum is RezervasyonDurumu.Opsiyon or RezervasyonDurumu.Kesin;

    /// <summary>Elde kalan para: alınan ödemeler eksi iadeler.</summary>
    public decimal Odenen => Hareketler.Sum(h => h.Tur switch
    {
        HareketTuru.Gelir => h.Tutar,
        HareketTuru.Iade => -h.Tutar,
        _ => 0
    });
    public decimal Kalan => Gecerli ? Toplam - Odenen : 0;
    /// <summary>İptalde kesinti düşülür. Süresi dolan kayıtta kesinti yoktur: eksik kapora aynen geri verilir.</summary>
    public decimal IadeEdilecek => Durum is RezervasyonDurumu.Iptal or RezervasyonDurumu.SuresiDoldu ? Math.Max(0, Odenen - IptalKesintisi) : 0;
}

public class RezervasyonKalemi
{
    public int Id { get; set; }
    public int RezervasyonId { get; set; }
    public required string Ad { get; set; }
    public int Adet { get; set; }
    public decimal BirimFiyat { get; set; }
    public decimal Tutar { get; set; }
}

public class Taksit
{
    public int Id { get; set; }
    public int RezervasyonId { get; set; }
    public int Sira { get; set; }
    public required string Ad { get; set; }
    public DateOnly Vade { get; set; }
    public decimal Tutar { get; set; }
}

public enum HareketTuru
{
    [Display(Name = "Gelir")] Gelir,
    [Display(Name = "Gider")] Gider,
    [Display(Name = "İade")] Iade
}

public enum OdemeYontemi
{
    [Display(Name = "Nakit")] Nakit,
    [Display(Name = "Havale / EFT")] Havale,
    [Display(Name = "Kart")] Kart
}

public class KasaHareketi
{
    public int Id { get; set; }
    public int SalonId { get; set; }
    public int? RezervasyonId { get; set; }
    public Rezervasyon? Rezervasyon { get; set; }
    public HareketTuru Tur { get; set; }
    public required string Kategori { get; set; }
    public decimal Tutar { get; set; }
    public DateOnly Tarih { get; set; }
    public OdemeYontemi Yontem { get; set; }
    public string Aciklama { get; set; } = "";
}
