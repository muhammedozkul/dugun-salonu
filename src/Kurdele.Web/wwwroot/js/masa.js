// Masa planı: masaları sürükle, davetlileri oturt. Her değişiklik sunucuya kaydedilir;
// sunucu reddederse (yer yok vb.) ekran eski hâline döner.
(() => {
  const veri = JSON.parse(document.getElementById("plan-verisi").textContent);
  const plan = document.getElementById("plan"), katman = document.getElementById("masalar");
  const havuz = document.getElementById("havuz"), kart = document.getElementById("masa-karti"), form = document.getElementById("mk-form");
  const SVG = "http://www.w3.org/2000/svg";
  let seciliMasa = null, seciliDavetli = null, yutulanTik = false;

  const oturanlar = m => veri.davetliler.filter(d => d.masa === m.id);
  const dolu = m => oturanlar(m).reduce((t, d) => t + d.kisi, 0);
  const yarimlar = m => m.tur === 1 ? [30 + m.kapasite * 3.2, 26] : m.tur === 2 ? [64, 24] : [Math.min(46, 25 + m.kapasite * 1.1), 0];

  async function gonder(yol, alanlar = {}) {
    try {
      const c = await fetch(`/dugun/${veri.id}/masalar/${yol}`, { method: "POST", headers: { Accept: "application/json", "X-Jeton": veri.jeton }, body: new URLSearchParams(alanlar) });
      const v = await c.json().catch(() => ({}));
      if (c.ok) return v;
      hataGoster(v.hata || "Kaydedilemedi. Sayfayı yenileyip yeniden dene.");
    } catch { hataGoster("Bağlantı yok, değişiklik kaydedilmedi."); }
    return null;
  }

  const el = (ad, oz, ust) => { const e = document.createElementNS(SVG, ad); for (const k in oz) e.setAttribute(k, oz[k]); ust?.append(e); return e; };

  function masaCiz(m) {
    const d = dolu(m), [a, b] = yarimlar(m);
    const g = el("g", { class: "sp-masa", transform: `translate(${m.x} ${m.y})`, "data-id": m.id, tabindex: 0, role: "button", "aria-label": `Masa ${m.ad}, ${m.kapasite} kişilik, ${d} dolu` });
    if (m.tur === 2) g.classList.add("gelin");
    if (m.id === seciliMasa) g.classList.add("secili");
    if (seciliDavetli) {
      const kisi = veri.davetliler.find(x => x.id === seciliDavetli);
      g.classList.add(m.kapasite - d + (kisi.masa === m.id ? kisi.kisi : 0) >= kisi.kisi ? "uygun" : "dar");
    }
    for (let i = 0; i < m.kapasite; i++) {
      let x, y;
      if (m.tur === 0) { const t = i / m.kapasite * 2 * Math.PI - Math.PI / 2; x = Math.cos(t) * (a + 9); y = Math.sin(t) * (a + 9); }
      else { const n = Math.ceil(m.kapasite / 2), s = i % n; x = -a + (s + .5) * 2 * a / n; y = i < n ? -b - 9 : b + 9; }
      el("circle", { class: "koltuk" + (i < d ? " dolu" : ""), cx: x.toFixed(1), cy: y.toFixed(1), r: 6 }, g);
    }
    if (m.tur === 0) el("circle", { class: "ust-yuz", r: a }, g); else el("rect", { class: "ust-yuz", x: -a, y: -b, width: 2 * a, height: 2 * b, rx: 8 }, g);
    const sinir = m.tur === 2 ? 14 : 12, kisa = m.ad.length > sinir ? m.ad.slice(0, sinir - 1) + "…" : m.ad;
    const ad = el("text", { class: "ad", y: -7 }, g); ad.textContent = kisa;
    if (m.tur !== 2 && kisa.length > 3) ad.style.fontSize = Math.max(9, Math.min(19, 2 * a * 1.6 / kisa.length)) + "px";
    el("text", { class: "doluluk", y: 12 }, g).textContent = `${d}/${m.kapasite}`;
    return g;
  }

  function cip(d, oturuyor) {
    const b = document.createElement("button"); b.type = "button"; b.className = "davetli-cip"; b.dataset.davetli = d.id;
    const n = document.createElement("i"), ad = document.createElement("span"), k = document.createElement("span");
    n.className = `taraf ${d.taraf}`; ad.textContent = d.ad; k.textContent = d.kisi; k.className = "sayi"; b.append(n, ad, k);
    b.setAttribute("aria-pressed", String(d.id === seciliDavetli));
    b.setAttribute("aria-label", `${d.ad}, ${d.kisi} kişi${oturuyor ? ", masadan kaldır" : ""}`);
    if (oturuyor) { const x = document.createElementNS(SVG, "svg"); x.setAttribute("class", "simge"); el("use", { href: "/img/simgeler.svg#kapat" }, x); b.append(x); }
    b.disabled = !veri.acik;
    return b;
  }

  function ciz() {
    const odak = document.activeElement?.closest?.(".sp-masa")?.dataset.id;
    katman.replaceChildren(...veri.masalar.map(masaCiz));
    if (odak) katman.querySelector(`[data-id="${odak}"]`)?.focus({ preventScroll: true });
    const kayma = havuz.scrollTop, yersiz = veri.davetliler.filter(d => !d.masa);
    havuz.replaceChildren(...yersiz.map(d => cip(d, false)));
    if (!yersiz.length) { const p = document.createElement("p"); p.className = "soluk"; p.textContent = veri.davetliler.length ? "Herkesin yeri hazır." : "Davetli listesi boş. Önce Davetliler sayfasından ekle."; havuz.append(p); }
    havuz.scrollTop = kayma;
    const ipucu = document.getElementById("havuz-ipucu");
    if (ipucu) ipucu.textContent = seciliDavetli ? "Şimdi yeşil görünen masalardan birine dokun." : "Davetliye, sonra masaya dokun. Bilgisayarda sürükleyebilirsin.";
    const kisi = l => l.reduce((t, d) => t + d.kisi, 0);
    document.getElementById("plan-ozet").textContent = `${veri.masalar.length} masa, ${veri.masalar.reduce((t, m) => t + m.kapasite, 0)} sandalye. ${kisi(veri.davetliler.filter(d => d.masa))} kişi oturdu, ${kisi(yersiz)} kişinin yeri yok.`;
    const m = veri.masalar.find(x => x.id === seciliMasa);
    kart.hidden = !m;
    if (!m) return;
    document.getElementById("mk-baslik").textContent = m.tur === 2 ? m.ad : `Masa ${m.ad}`;
    const l = oturanlar(m).map(d => { const li = document.createElement("li"); li.append(cip(d, true)); return li; });
    if (!l.length) { const li = document.createElement("li"); li.className = "soluk"; li.textContent = "Bu masa boş."; l.push(li); }
    document.getElementById("mk-oturanlar").replaceChildren(...l);
  }

  function masaSec(id) {
    seciliMasa = id;
    const m = veri.masalar.find(x => x.id === id);
    if (m && form) { form.elements.ad.value = m.ad; form.elements.kapasite.value = m.kapasite; }
    ciz();
  }

  async function oturt(davetliId, masaId) {
    const v = await gonder("oturt", { davetli: davetliId, masa: masaId });
    if (!v) return;
    veri.davetliler.find(d => d.id === davetliId).masa = v.masa;
    if (seciliDavetli === davetliId) seciliDavetli = null;
    ciz();
  }
  const masayaDokun = id => { if (seciliDavetli) oturt(seciliDavetli, id); else masaSec(seciliMasa === id ? null : id); };

  // ---- Masayı sürükleme (fare, parmak ve kalem aynı kodla) ----
  const nokta = o => new DOMPoint(o.clientX, o.clientY).matrixTransform(plan.getScreenCTM().inverse());
  katman.addEventListener("pointerdown", o => {
    const g = o.target.closest(".sp-masa");
    if (!g || o.button) return;
    const m = veri.masalar.find(x => x.id === +g.dataset.id), ilk = nokta(o), eski = { x: m.x, y: m.y };
    let tasindi = false;
    const tasi = p => {
      const n = nokta(p);
      if (!tasindi && Math.hypot(n.x - ilk.x, n.y - ilk.y) < 6) return;
      if (!veri.acik || seciliDavetli) return;
      tasindi = true; g.classList.add("suruklenen");
      m.x = Math.round(Math.min(970, Math.max(30, eski.x + n.x - ilk.x))); m.y = Math.round(Math.min(670, Math.max(30, eski.y + n.y - ilk.y)));
      g.setAttribute("transform", `translate(${m.x} ${m.y})`);
    };
    const bitir = async p => {
      removeEventListener("pointermove", tasi); removeEventListener("pointerup", bitir); removeEventListener("pointercancel", bitir);
      g.classList.remove("suruklenen");
      if (p.type === "pointercancel") { Object.assign(m, eski); ciz(); return; }
      if (!tasindi) { masayaDokun(m.id); return; }
      if (!await gonder(`${m.id}/tasi`, { x: m.x, y: m.y })) { Object.assign(m, eski); ciz(); }
    };
    addEventListener("pointermove", tasi); addEventListener("pointerup", bitir); addEventListener("pointercancel", bitir);
  });
  katman.addEventListener("keydown", async o => {
    const g = o.target.closest(".sp-masa"); if (!g) return;
    const m = veri.masalar.find(x => x.id === +g.dataset.id);
    if (o.key === "Enter" || o.key === " ") { o.preventDefault(); masayaDokun(m.id); return; }
    const y = { ArrowLeft: [-10, 0], ArrowRight: [10, 0], ArrowUp: [0, -10], ArrowDown: [0, 10] }[o.key];
    if (!y || !veri.acik) return;
    o.preventDefault();
    const v = await gonder(`${m.id}/tasi`, { x: m.x + y[0], y: m.y + y[1] });
    if (v) { m.x = v.x; m.y = v.y; ciz(); }
  });

  // ---- Davetli: dokun-seç ya da fareyle sürükle ----
  havuz.addEventListener("click", o => {
    const b = o.target.closest("[data-davetli]");
    if (!b || yutulanTik) { yutulanTik = false; return; }
    const id = +b.dataset.davetli;
    seciliDavetli = seciliDavetli === id ? null : id;
    ciz();
    havuz.querySelector(`[data-davetli="${id}"]`)?.focus({ preventScroll: true });
  });
  havuz.addEventListener("pointerdown", o => {
    const b = o.target.closest("[data-davetli]");
    if (!b || o.pointerType !== "mouse" || o.button) return;
    const id = +b.dataset.davetli, bas = [o.clientX, o.clientY];
    let h = null;
    const tasi = p => {
      if (!h && Math.hypot(p.clientX - bas[0], p.clientY - bas[1]) < 6) return;
      if (!h) { h = document.createElement("div"); h.className = "cip-hayalet"; h.textContent = veri.davetliler.find(d => d.id === id).ad; document.body.append(h); }
      h.style.left = p.clientX + 10 + "px"; h.style.top = p.clientY + 10 + "px";
    };
    const bitir = p => {
      removeEventListener("pointermove", tasi); removeEventListener("pointerup", bitir);
      if (!h) return;
      h.remove(); yutulanTik = true; setTimeout(() => { yutulanTik = false; });
      const g = document.elementFromPoint(p.clientX, p.clientY)?.closest(".sp-masa");
      if (g) oturt(id, +g.dataset.id);
    };
    addEventListener("pointermove", tasi); addEventListener("pointerup", bitir);
  });
  document.getElementById("mk-oturanlar").addEventListener("click", o => { const b = o.target.closest("[data-davetli]"); if (b) oturt(+b.dataset.davetli, 0); });
  document.getElementById("mk-kapat").addEventListener("click", () => masaSec(null));
  document.addEventListener("keydown", o => { if (o.key === "Escape" && (seciliDavetli || seciliMasa)) { seciliDavetli = null; masaSec(null); } });

  // ---- Masa ekle, düzenle, sil ----
  document.querySelectorAll("[data-masa-ekle]").forEach(b => b.addEventListener("click", async () => {
    b.disabled = true;
    const m = await gonder("ekle", { tur: b.dataset.masaEkle });
    b.disabled = false;
    if (m) { veri.masalar.push(m); masaSec(m.id); }
  }));
  form?.addEventListener("submit", async o => {
    o.preventDefault();
    const v = await gonder(`${seciliMasa}/guncelle`, { ad: form.elements.ad.value, kapasite: form.elements.kapasite.value });
    if (v) { Object.assign(veri.masalar.find(m => m.id === v.id), v); masaSec(v.id); }
  });
  document.getElementById("mk-sil")?.addEventListener("click", async () => {
    const id = seciliMasa;
    if (!await gonder(`${id}/sil`)) return;
    veri.masalar = veri.masalar.filter(m => m.id !== id);
    veri.davetliler.forEach(d => { if (d.masa === id) d.masa = null; });
    masaSec(null);
  });
  ciz();
})();
