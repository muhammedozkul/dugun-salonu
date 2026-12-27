using Kurdele.Web.Altyapi;
using Kurdele.Web.Modeller;
using Kurdele.Web.Veri;

namespace Kurdele.Web.Servisler;

public class BildirimServisi(KurdeleDb db, TimeProvider saat)
{
    /// <summary>Yalnız ekler; kaydetmeyi çağıran yapar ki asıl işlemle birlikte ya hep ya hiç olsun.</summary>
    public void Ekle(int? kullaniciId, string metin, string bag)
    {
        if (kullaniciId is { } id)
            db.Bildirimler.Add(new() { KullaniciId = id, Metin = metin, Bag = bag, Zaman = saat.Simdi() });
    }
}
