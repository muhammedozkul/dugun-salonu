using System.ComponentModel.DataAnnotations;

namespace Kurdele.Web.Modeller;

public enum MasaTuru
{
    [Display(Name = "Yuvarlak")] Yuvarlak,
    [Display(Name = "Uzun")] Uzun,
    [Display(Name = "Gelin masası")] Gelin
}

/// <summary>Konum 1000 × 700'lük sanal salon planındadır; ekran boyutundan bağımsız kalır.</summary>
public class Masa
{
    public int Id { get; set; }
    public int RezervasyonId { get; set; }
    public required string Ad { get; set; }
    public MasaTuru Tur { get; set; }
    public int X { get; set; }
    public int Y { get; set; }
    public int Kapasite { get; set; }
    public List<Davetli> Davetliler { get; set; } = [];
}

public enum Taraf
{
    [Display(Name = "Gelin tarafı")] Gelin,
    [Display(Name = "Damat tarafı")] Damat,
    [Display(Name = "Ortak")] Ortak
}

public enum Katilim
{
    [Display(Name = "Cevap bekleniyor")] Bekliyor,
    [Display(Name = "Geliyor")] Geliyor,
    [Display(Name = "Gelmiyor")] Gelmiyor
}

public class Davetli
{
    public int Id { get; set; }
    public int RezervasyonId { get; set; }
    public required string Ad { get; set; }
    public int KisiSayisi { get; set; } = 1;         // "Yılmaz ailesi, 4 kişi"
    public Taraf Taraf { get; set; }
    public Katilim Katilim { get; set; }
    public string Not { get; set; } = "";
    public int? MasaId { get; set; }
    public Masa? Masa { get; set; }
}

public class AkisAdimi
{
    public int Id { get; set; }
    public int RezervasyonId { get; set; }
    public TimeOnly Saat { get; set; }
    public required string Baslik { get; set; }
    public string Sorumlu { get; set; } = "";
    public bool Tamam { get; set; }

    /// <summary>Gece yarısından sonraki adımlar (00:30) listenin sonuna gelsin.</summary>
    public int SiraDakikasi => (Saat.Hour < 6 ? 24 * 60 : 0) + Saat.Hour * 60 + Saat.Minute;
}

public class Personel
{
    public int Id { get; set; }
    public int SalonId { get; set; }
    public required string Ad { get; set; }
    public required string Gorev { get; set; }
    public string Telefon { get; set; } = "";
    public decimal Yevmiye { get; set; }
    public bool Aktif { get; set; } = true;
    public List<Gorevlendirme> Gorevler { get; set; } = [];
}

public class Gorevlendirme
{
    public int Id { get; set; }
    public int RezervasyonId { get; set; }
    public Rezervasyon? Rezervasyon { get; set; }
    public int PersonelId { get; set; }
    public Personel? Personel { get; set; }
    public decimal Yevmiye { get; set; }             // o günkü ücret; personelin ücreti sonra değişebilir
    public bool Odendi { get; set; }
}
