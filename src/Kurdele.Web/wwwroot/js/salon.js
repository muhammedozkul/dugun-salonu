// Salon sayfası: takvimden gün seçme, ay değiştirme, canlı fiyat.
(() => {
  const form = document.getElementById("teklif");
  const slug = form.dataset.slug;
  const govde = document.getElementById("takvim-govde");
  const tarih = document.getElementById("secili-tarih");
  const ozet = document.getElementById("tarih-ozeti");
  const hesap = document.getElementById("hesap");
  const kisi = document.getElementById("kisi");
  const giris = document.getElementById("giris-bagi");
  const HAL = { Bos: "boş", Dolu: "dolu", Opsiyon: "tutuluyor", Kapali: "kapalı" };
  const seans = () => form.elements.seans.value;

  function boya() {
    const s = seans();
    govde.querySelector(".takvim").dataset.seans = s;
    let secildi = null;
    govde.querySelectorAll(".gun").forEach(g => {
      const hal = s === "Gunduz" ? g.dataset.gunduz : g.dataset.aksam;
      const bos = hal === "Bos" && !g.disabled;
      const secili = g.dataset.gun === tarih.value;
      if (secili) secildi = { g, bos };
      g.setAttribute("aria-disabled", String(!bos));
      g.setAttribute("aria-pressed", String(secili && bos));
      g.setAttribute("aria-label", `${g.dataset.uzun}, ${g.disabled ? "geçti" : HAL[hal]}`);
    });
    if (secildi && !secildi.bos) { tarih.value = ""; ozet.textContent = "O gün bu seansta dolu, başka bir gün seç"; }
    else if (secildi) ozet.textContent = `${secildi.g.dataset.uzun}, ${s === "Gunduz" ? "gündüz" : "akşam"}`;
  }

  govde.addEventListener("click", async o => {
    const gun = o.target.closest(".gun");
    if (gun) {
      if (gun.getAttribute("aria-disabled") === "true") return;
      tarih.value = gun.dataset.gun;
      boya(); hesapla();
      return;
    }
    const git = o.target.closest("[data-ay-git]");
    if (!git) return;
    const yon = git.getAttribute("aria-label");
    try {
      const c = await fetch(`/salon/${slug}/takvim?ay=${git.dataset.ayGit}`);
      if (!c.ok) throw 0;
      govde.innerHTML = await c.text();
      boya();
      const yeni = [...govde.querySelectorAll("[data-ay-git]")];
      (yeni.find(b => b.getAttribute("aria-label") === yon && !b.disabled) || yeni.find(b => !b.disabled)).focus({ preventScroll: true });
    } catch { hataGoster("Takvim yüklenemedi. Bağlantını kontrol edip yeniden dene."); }
  });

  const satir = (ad, tutar, sinif = "") => {
    const d = document.createElement("div"); d.className = sinif;
    const t = document.createElement("dt"), v = document.createElement("dd");
    t.textContent = ad; v.textContent = tutar; v.className = "sayi"; d.append(t, v); return d;
  };
  const secimler = () => {
    const p = new URLSearchParams();
    for (const ad of ["paket", "kisi", "tarih"]) if (form.elements[ad]?.value) p.set(ad, form.elements[ad].value);
    form.querySelectorAll("[name=ekstra]:checked").forEach(e => p.append("ekstra", e.value));
    return p;
  };
  let sira = 0, bekle;
  async function hesapla() {
    const p = secimler();
    if (giris) { const q = new URLSearchParams(p); q.set("seans", seans()); giris.href = `/giris?don=${encodeURIComponent(`/salon/${slug}?${q}`)}`; }
    const no = ++sira;
    if (!p.get("paket") || !kisi.checkValidity() || !kisi.value) { hesap.replaceChildren(); return; }
    try {
      const c = await fetch(`/salon/${slug}/hesapla?${p}`, { headers: { Accept: "application/json" } });
      const v = await c.json();
      if (no !== sira) return;                     // daha yeni bir hesap yolda, eskisini yazma
      if (!c.ok) { hesap.replaceChildren(satir(v.hata, "")); return; }
      hesap.replaceChildren(...v.kalemler.map(k => satir(k.adet > 1 ? `${k.ad} × ${k.adet}` : k.ad, k.tutar)),
        satir("Tahmini toplam", v.toplam, "toplam"), satir("Kapora", v.kapora));
    } catch { if (no === sira) hesap.replaceChildren(satir("Fiyat şu an hesaplanamadı.", "")); }
  }
  form.addEventListener("input", o => {
    if (o.target.name === "not") return;
    if (o.target.name === "seans") boya();
    clearTimeout(bekle); bekle = setTimeout(hesapla, 200);
  });
  form.addEventListener("submit", o => {
    if (tarih.value) return;
    o.preventDefault(); o.stopImmediatePropagation();
    hataGoster("Önce takvimden boş bir gün seç.");
    document.getElementById("takvim").scrollIntoView();
  }, true);

  document.querySelectorAll("[data-foto]").forEach(d => d.addEventListener("click", () => {
    document.getElementById("vitrin").src = d.dataset.foto;
    document.querySelectorAll("[data-foto]").forEach(x => x.setAttribute("aria-pressed", String(x === d)));
  }));
  boya(); hesapla();
})();
