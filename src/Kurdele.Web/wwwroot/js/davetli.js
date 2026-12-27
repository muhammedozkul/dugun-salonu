// Davetli listesinde yazdıkça süzme (Türkçe büyük/küçük harf kuralıyla)
document.getElementById("davetli-ara").addEventListener("input", o => {
  const a = o.target.value.trim().toLocaleLowerCase("tr");
  document.querySelectorAll("#davetli-listesi > li").forEach(l => { l.hidden = !l.dataset.ad.includes(a); });
});
