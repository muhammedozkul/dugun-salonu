using Kurdele.Web.Altyapi;
using Kurdele.Web.Modeller;
using Kurdele.Web.Servisler;
using Kurdele.Web.Veri;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Kurdele.Web.Controllers;

public record CiftEkrani(List<Rezervasyon> Rezervasyonlar, List<Talep> Talepler, Dictionary<int, string> PaketAdlari);

[Authorize(Roles = nameof(Rol.Cift)), Route("taleplerim")]
public class CiftController(KurdeleDb db, RezervasyonServisi servis, TakvimServisi takvim) : TabanController(db)
{
    [HttpGet("")]
    public async Task<IActionResult> Taleplerim()
    {
        await takvim.SuresiDolanlariKapat();
        var rez = await Db.Rezervasyonlar.AsNoTracking().AsSplitQuery().Include(r => r.Salon!.Fotolar).Include(r => r.Hareketler).Include(r => r.Taksitler)
            .Where(r => r.CiftId == KullaniciId).OrderBy(r => r.Tarih).ToListAsync();
        var talepler = await Db.Talepler.AsNoTracking().Include(t => t.Salon!.Fotolar).Where(t => t.CiftId == KullaniciId)
            .OrderByDescending(t => t.Id).ToListAsync();
        var idler = talepler.Select(t => t.PaketId).Distinct().ToList();
        return View(new CiftEkrani(rez, talepler, await Db.Paketler.Where(p => idler.Contains(p.Id)).ToDictionaryAsync(p => p.Id, p => p.Ad)));
    }

    [HttpPost("{id:int}/kabul")]
    public async Task<IActionResult> Kabul(int id, string birinci = "", string ikinci = "")
    {
        var r = await servis.TeklifiKabulEt(KullaniciId, id, Zorunlu(birinci, 80, "Birinci ad"), Zorunlu(ikinci, 80, "İkinci ad"));
        Bildir($"Tarihi sizin için tuttuk. {r.OpsiyonSon!.Value.Orta()} akşamına kadar kaporayı salona ödeyin.");
        return Redirect($"/dugun/{r.Id}");
    }

    [HttpPost("{id:int}/vazgec")]
    public async Task<IActionResult> Vazgec(int id)
    {
        await servis.Vazgec(KullaniciId, id);
        Bildir("Talebinden vazgeçtin, salona haber verdik.");
        return Redirect("/taleplerim");
    }
}
