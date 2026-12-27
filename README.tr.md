[English](README.md) · **Türkçe**

# Kurdele: düğün salonu platformu

Çiftler tarihlerini yazıp o gün boş olan salonları görür, teklif ister ve düğününü tek dosyadan yönetir.
Salonlar takvimini, kaporasını, sözleşmesini, masa düzenini ve ekibini aynı panelden yürütür.

> Deneme sürümü: salonlar, kişiler, fiyatlar ve yorumlar örnektir. "Kurdele" çalışma adıdır.

![Açılış sayfası: "O gün hangi salon boş?"](media/acilis.jpg)

| Takvim | Masa düzeni |
|---|---|
| ![Salon takvimi](media/takvim.jpg) | ![Masa düzeni](media/masa.jpg) |
| **Düğün dosyası** | **Kasa** |
| ![Ödeme planı](media/dosya.jpg) | ![Kasa ve aylık grafik](media/kasa.jpg) |

## Çalıştırma

Gereken: [.NET 10 SDK](https://dotnet.microsoft.com).

- **Mac:** `Kurdele.command` dosyasına çift tıkla.
- **Terminal:** `cd src/Kurdele.Web`, sonra `dotnet run`.

Adres: http://127.0.0.1:8784. İlk açılışta veritabanı kurulur ve örnek veriyle dolar.
Kayıtlar `src/Kurdele.Web/kayitlar/` klasöründe durur; klasörü silersen örnek veri baştan oluşur.

### Deneme hesapları

| Rol | E-posta |
|---|---|
| Çift (kesinleşmiş düğün) | `cift@kurdele.test` |
| Çift (teklif aşamasında) | `selin@kurdele.test` |
| Salon sahibi | `salon@kurdele.test` |
| Onay bekleyen salon | `basvuru@kurdele.test` |
| Platform yöneticisi | `yonetim@kurdele.test` |

Hepsinin şifresi: `deneme1234`. Örnek veriyi kapatmak için `appsettings.json` içinde `"OrnekVeri": false` yap.

## Neler var

- **Salon arama:** şehir, tarih, seans, kişi sayısı, mekân türü ve kişi başı fiyata göre; yalnız o gün gerçekten boş olanlar.
- **Teklif ve rezervasyon:** talep → teklif → kabul. Tarih birkaç gün tutulur, kapora işlenince kesinleşir.
- **Kapora, taksit, kasa:** düğün tarihine göre ödeme planı, geciken ödemeler, gelir ve gider, 12 aylık grafik.
- **Paket, ekstra, sözleşme:** kişi başı ve sabit ücretler, hafta sonu farkı, yazdırılabilir (PDF) sözleşme.
- **Davetli ve masa düzeni:** toplu davetli ekleme, sürükle bırak masalar, yersizleri otomatik yerleştirme.
- **Personel ve düğün günü:** görevlendirme, yevmiye, saat saat akış listesi.
- **Yönetim:** salon başvurularını onaylama, askıya alma, üyeler.

## Teknik

ASP.NET Core MVC, EF Core ve SQLite; arayüzde hazır kütüphane yok, düz CSS ve JavaScript.

- Aynı salon, gün ve seans iki kez satılamaz: bunu kodun yanı sıra veritabanındaki filtreli benzersiz indeks de engeller.
- Para kuruş olarak tam sayı saklanır; ödeme işlemleri tek işlem (transaction) içinde yapılır.
- Şifreler özet olarak saklanır, formlar CSRF jetonuyla korunur, giriş denemeleri sınırlıdır.
- Testler: `dotnet test` (38 test).

```
src/Kurdele.Web/
  Modeller/     tablolar
  Veri/         veritabanı, göçler, örnek veri
  Servisler/    iş kuralları (rezervasyon, ödeme planı, iptal, masa dizme)
  Controllers/  sayfalar
  Views/        görünümler
  wwwroot/      stil, betik, çizimler
tests/          testler
```

## Bilinen sınırlar

- İnternetten ödeme yok; salon aldığı ödemeyi elle işler.
- E-posta ve SMS gönderilmez; bildirimler uygulamanın içindedir.
- Bir salon hesabı bir salon yönetir.
- Sözleşme metni taslaktır; gerçek kullanımdan önce bir avukat okumalıdır.

Yazı tipleri: Yeseva One ve Figtree (SIL Open Font License 1.1). Mekân çizimleri `araclar/sahne_ciz.py` ile üretilmiştir.
