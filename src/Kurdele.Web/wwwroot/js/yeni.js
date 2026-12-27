// Yeni kayıt formunda fiyatı yazdıkça hesaplar (hesap sunucudaki aynı fonksiyondan gelir).
(() => {
  const form = document.getElementById("teklif"); if (!form) return;
  const hesap = document.getElementById("hesap");
  let sira = 0, bekle;
  async function hesapla() {
    const f = new FormData(form), p = new URLSearchParams({ paket: f.get("Paket") ?? "", kisi: f.get("Kisi") ?? "" });
    if (f.get("Tarih")) p.set("tarih", f.get("Tarih"));
    f.getAll("Ekstra").forEach(e => p.append("ekstra", e));
    const no = ++sira;
    if (!f.get("Paket") || !f.get("Kisi")) return;
    try {
      const c = await fetch(`/salon/${form.dataset.slug}/hesapla?${p}`, { headers: { Accept: "application/json" } }), v = await c.json();
      if (no !== sira) return;
      const satirlar = c.ok ? [...v.kalemler.map(k => [k.adet > 1 ? `${k.ad} × ${k.adet}` : k.ad, k.tutar]), ["Toplam", v.toplam, "toplam"], ["Kapora", v.kapora]] : [[v.hata, ""]];
      hesap.replaceChildren(...satirlar.map(([ad, tutar, s]) => { const d = document.createElement("div"), t = document.createElement("dt"), x = document.createElement("dd"); d.className = s || ""; t.textContent = ad; x.textContent = tutar; x.className = "sayi"; d.append(t, x); return d; }));
    } catch { hesap.replaceChildren(); }
  }
  form.addEventListener("input", () => { clearTimeout(bekle); bekle = setTimeout(hesapla, 200); });
  hesapla();
})();
