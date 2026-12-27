using System.ComponentModel.DataAnnotations;

namespace Kurdele.Web.Modeller;

public enum SalonTuru
{
    [Display(Name = "Balo salonu")] BaloSalonu,
    [Display(Name = "Kır bahçesi")] KirBahcesi,
    [Display(Name = "Tarihi konak")] TarihiKonak,
    [Display(Name = "Sahil mekânı")] SahilMekani,
    [Display(Name = "Teras")] Teras,
    [Display(Name = "Davet teknesi")] DavetTeknesi
}

public enum SalonDurumu
{
    [Display(Name = "Onay bekliyor")] OnayBekliyor,
    [Display(Name = "Yayında")] Yayinda,
    [Display(Name = "Düzeltme istendi")] DuzeltmeIstendi,
    [Display(Name = "Askıda")] Askida
}

/// <summary>Bir günde iki düğün olabilir: gündüz ve akşam.</summary>
public enum Seans
{
    [Display(Name = "Gündüz")] Gunduz,
    [Display(Name = "Akşam")] Aksam
}

// [Flags]: birden çok olanak tek sayıda tutulur (Otopark | Sahne gibi).
[Flags]
public enum Olanak
{
    Yok = 0,
    [Display(Name = "Otopark")] Otopark = 1,
    [Display(Name = "Açık alan")] AcikAlan = 2,
    [Display(Name = "Kapalı alan")] KapaliAlan = 4,
    [Display(Name = "Gelin odası")] GelinOdasi = 8,
    [Display(Name = "Engelli erişimi")] EngelliErisimi = 16,
    [Display(Name = "Sahne ve ses")] Sahne = 32,
    [Display(Name = "Deniz manzarası")] DenizManzarasi = 64,
    [Display(Name = "Klima")] Klima = 128,
    [Display(Name = "Yağmura karşı kapalı alan")] YagmurPlani = 256,
    [Display(Name = "Dışarıdan yemek serbest")] DisaridanYemek = 512
}

public class Salon
{
    public int Id { get; set; }
    public int SahipId { get; set; }
    public Kullanici? Sahip { get; set; }

    public required string Ad { get; set; }
    public required string Slug { get; set; }        // adresteki ad: /salon/gulbahce-kir-bahcesi
    public SalonTuru Tur { get; set; }
    public required string Il { get; set; }
    public required string Ilce { get; set; }
    public string Adres { get; set; } = "";
    public string Aciklama { get; set; } = "";
    public string Unvan { get; set; } = "";          // sözleşmede yazan işletme unvanı
    public string VergiNo { get; set; } = "";
    public int EnAzKisi { get; set; }
    public int Kapasite { get; set; }
    public Olanak Olanaklar { get; set; }

    public SalonDurumu Durum { get; set; }
    public string YoneticiNotu { get; set; } = "";

    // Fiyat ve iptal kuralları: salon panelden değiştirir.
    public int HaftaSonuFarki { get; set; }          // yüzde
    public int KaporaYuzdesi { get; set; } = 20;
    public int KesintiYuzdesi { get; set; } = 10;    // 31 günden az kala iptalde
    public int OpsiyonGun { get; set; } = 3;         // kapora için tarih kaç gün tutulur
    public int SahneNo { get; set; } = 1;            // fotoğraf yoksa gösterilen çizim (1-3)

    public List<Paket> Paketler { get; set; } = [];
    public List<Ekstra> Ekstralar { get; set; } = [];
    public List<SalonFoto> Fotolar { get; set; } = [];
    public List<Yorum> Yorumlar { get; set; } = [];
    public List<Rezervasyon> Rezervasyonlar { get; set; } = [];
    public List<KapaliGun> KapaliGunler { get; set; } = [];
}

public class Paket
{
    public int Id { get; set; }
    public int SalonId { get; set; }
    public required string Ad { get; set; }
    public decimal KisiBasi { get; set; }
    public decimal SabitUcret { get; set; }          // salon kirası gibi kişi sayısından bağımsız kısım
    public string Icerik { get; set; } = "";         // her satır bir madde
    public bool Aktif { get; set; } = true;

    public IEnumerable<string> Maddeler =>
        Icerik.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
}

public class Ekstra
{
    public int Id { get; set; }
    public int SalonId { get; set; }
    public required string Ad { get; set; }
    public decimal Fiyat { get; set; }
    public bool KisiBasiMi { get; set; }
    public bool Aktif { get; set; } = true;
}

public class SalonFoto
{
    public int Id { get; set; }
    public int SalonId { get; set; }
    public required string Dosya { get; set; }
}

/// <summary>Salonun kendisinin kapattığı gün (bakım, özel davet).</summary>
public class KapaliGun
{
    public int Id { get; set; }
    public int SalonId { get; set; }
    public DateOnly Tarih { get; set; }
    public Seans Seans { get; set; }
    public string Neden { get; set; } = "";
}

public class Yorum
{
    public int Id { get; set; }
    public int SalonId { get; set; }
    public Salon? Salon { get; set; }
    public int RezervasyonId { get; set; }
    public required string Yazan { get; set; }
    public int Puan { get; set; }
    public string Metin { get; set; } = "";
    public string Cevap { get; set; } = "";
    public DateTime Zaman { get; set; }
}
