namespace Kurdele.Web.Modeller;

public enum Rol { Cift, Salon, Yonetici }

public class Kullanici
{
    public int Id { get; set; }
    public required string AdSoyad { get; set; }
    public required string Eposta { get; set; }      // her zaman küçük harfle saklanır
    public string Telefon { get; set; } = "";
    public string SifreOzeti { get; set; } = "";
    public Rol Rol { get; set; }
    public bool Aktif { get; set; } = true;
    public DateTime Olusturuldu { get; set; }
}

public class Bildirim
{
    public int Id { get; set; }
    public int KullaniciId { get; set; }
    public Kullanici? Kullanici { get; set; }
    public required string Metin { get; set; }
    public required string Bag { get; set; }
    public bool Okundu { get; set; }
    public DateTime Zaman { get; set; }
}
