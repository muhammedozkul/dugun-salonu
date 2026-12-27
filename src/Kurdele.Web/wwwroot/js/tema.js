// Sayfa çizilmeden önce çalışır ki koyu temada beyaz parlama olmasın.
(() => {
  try { const t = localStorage.getItem("kurdele-tema"); if (t) document.documentElement.dataset.tema = t; } catch { /* depolama kapalı olabilir */ }
})();
