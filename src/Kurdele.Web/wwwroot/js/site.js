// Bütün sayfalarda ortak küçük davranışlar.
const $ = (s, k = document) => k.querySelector(s);
const $$ = (s, k = document) => [...k.querySelectorAll(s)];

// Tema düğmesi
$$("[data-tema-degistir]").forEach(d => d.addEventListener("click", () => {
  const kok = document.documentElement;
  const koyu = kok.dataset.tema ? kok.dataset.tema === "koyu" : matchMedia("(prefers-color-scheme: dark)").matches;
  kok.dataset.tema = koyu ? "acik" : "koyu";
  try { localStorage.setItem("kurdele-tema", kok.dataset.tema); } catch { /* yalnız bu sayfada kalır */ }
}));

// Açılır menüler: dışarı tıklayınca ve Escape ile kapanır
const menuler = $$(".hesap-menu, .kendini-kapat");
document.addEventListener("click", o => menuler.forEach(m => { if (!m.contains(o.target)) m.open = false; }));
document.addEventListener("keydown", o => {
  if (o.key === "Escape") menuler.forEach(m => { if (m.open) { m.open = false; $("summary", m).focus(); } });
});

// Süzgeç kutusu geniş ekranda hep açık durur
const genis = matchMedia("(min-width: 980px)");
$$("[data-genis-acik]").forEach(k => { const ayarla = () => { if (genis.matches) k.open = true; }; ayarla(); genis.addEventListener("change", ayarla); });

// Geri dönülemeyen işlemlerden önce sor: <form data-onay="Soru?" data-onay-dugme="Sil">
const kutu = $("#onay-kutusu");
let bekleyen = null;
document.addEventListener("submit", o => {
  const f = o.target;
  if (f.dataset.onay && !f.dataset.onaylandi) {
    o.preventDefault();
    bekleyen = { f, dugme: o.submitter };
    $("#onay-metin").textContent = f.dataset.onay;
    $("#onay-evet").textContent = f.dataset.onayDugme || "Evet";
    kutu.showModal();
    return;
  }
  // Çift tıklama aynı ödemeyi iki kez göndermesin
  if (f.method === "post") setTimeout(() => $$("button:not([type=button])", f).forEach(b => { b.disabled = true; }));
});
$("#onay-evet").addEventListener("click", () => { kutu.close(); bekleyen.f.dataset.onaylandi = "1"; bekleyen.f.requestSubmit(bekleyen.dugme || undefined); });
$("#onay-hayir").addEventListener("click", () => kutu.close());
// Tarayıcıda geri gelince düğmeler kilitli kalmasın
addEventListener("pageshow", o => { if (o.persisted) $$("form button[disabled]").forEach(b => { b.disabled = false; }); });

// Pencere açan düğmeler: <button data-pencere="kimlik">
$$("[data-pencere]").forEach(d => d.addEventListener("click", () => document.getElementById(d.dataset.pencere).showModal()));
$$("dialog [data-kapat]").forEach(d => d.addEventListener("click", () => d.closest("dialog").close()));

// Dar ekranda etkin sekme görünür alanın ortasına gelsin
const sekme = $(".sekmeler [aria-current]");
if (sekme) sekme.parentElement.scrollLeft = sekme.offsetLeft - (sekme.parentElement.clientWidth - sekme.offsetWidth) / 2 - sekme.parentElement.offsetLeft;

$$("[data-yazdir]").forEach(d => d.addEventListener("click", () => print()));

// Kapora alınınca altın takma anı
const takma = $(".takma");
if (takma) {
  const kapat = () => takma.close();
  takma.showModal();
  takma.addEventListener("click", kapat);
}

// Kısa süre görünen hata
let hataZaman;
window.hataGoster = metin => {
  const h = $("#canli-hata");
  h.textContent = metin; h.hidden = false;
  clearTimeout(hataZaman); hataZaman = setTimeout(() => { h.hidden = true; }, 5000);
};
