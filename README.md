# BatchBuy — B2B Toplu Satın Alma Pazaryeri

**BatchBuy**, kafe, restoran, fırın, KOBİ ve kurumsal işletmelerin süreli toplu satın alma kampanyalarında bir araya gelerek daha avantajlı birim fiyatlara ulaşmasını sağlayan **ASP.NET Core MVC (.NET 10 LTS)** tabanlı bir B2B pazaryeri uygulamasıdır.

> **Akademik Simülasyon Bildirimi:** Ödeme bekletme, işletme doğrulama, satıcı onayı ve belge inceleme süreçleri tamamen **akademik simülasyondur**. Uygulama gerçek ödeme ağ geçidi, banka transferi, e-Devlet veya GİB entegrasyonu içermez; gerçek kart bilgisi toplamaz.

---

## Temel Özellikler

- **Kimlik Doğrulama & Roller:** ASP.NET Core Identity ile `Buyer`, `Seller`, `Admin` rolleri, `Beni Hatırla`, hesap askıya alma / yeniden aktifleştirme.
- **İşletme Profili & Doğrulama:** VKN (10 hane) / TCKN (11 hane) format kontrolü, birden fazla teslimat adresi, özel belge yükleme (`App_Data/uploads/documents/`).
- **Ürün ve Katalog Yönetimi:** Yönetici tarafından yönetilen kategoriler ve ölçü birimleri, satıcı ürün ekleme ve güvenli görsel yükleme (magic-byte + boyut kontrolü).
- **Kampanya Yaşam Döngüsü:** `Taslak` → `Planlandı` → `Aktif` → `Kapandı` → `Sonuçlandı` (`İptal Edildi` desteği), 1–5 indirim kademesi, yayın sonrası alan kilitleme, arka plan zamanlayıcısı (`CampaignSchedulerHostedService`).
- **Global Zaman Çizelgesi:**
  - 1. Gün (0–24s): Ücretsiz rezervasyon veya doğrudan ödeme.
  - 2. Gün (24–48s): Mevcut rezervasyonlar ödenebilir; yeni alıcılar doğrudan öder.
  - 48s Sonrası: Ödenmemiş rezervasyonlar sona erer, yalnızca doğrudan ödeme kabul edilir.
  - Son 30/60 dk: Son dakika penceresi.
- **Eşit Nihai İndirim & Cashback:** Kampanya kapandığında tüm ödenmiş alıcılar aynı nihai indirim oranını alır. Aradaki fark **Cashback** olarak tanımlanır (`Cashback` ve `İade` ayrı kavramlardır ve çifte ödeme engellenir).
- **Sepetim & Simülasyon Ödeme:** Çoklu kampanya sepeti, başarılı/başarısız ödeme simülasyonu, `RowVersion` ve veritabanı işlemi ile stok ve alıcı limiti güvenliği.
- **Sipariş Karşılama & Kargo:** Yalnızca sonuçlanmış kampanyalar için hazırlık ve manuel kargo takip girişi, alıcı teslimat onayı ve 7 gün sonra otomatik tamamlama.
- **İtiraz, İade ve Denetim Kaydı:** Sipariş başına tek itiraz, tek satıcı yanıtı, yönetici kararı (`Satıcıya Aktar` / `Tam İade` / `Kısmi İade`), değiştirilemez `AdminActionLog`.
- **Bildirim Kutusu:** Uygulama içi okundu/okunmadı bildirim sistemi.
- **Türkçe Kültür & Zaman:** `tr-TR` para/sayı formatı (`1.250,00 ₺`), virgül-ondalık giriş desteği, `Europe/Istanbul` gösterimi ve UTC veritabanı kaydı.

---

## Teknoloji Yığını

- **Framework:** ASP.NET Core MVC (`net10.0`)
- **ORM:** Entity Framework Core 10 (Code-First, Migrations)
- **Veritabanı:** Microsoft SQL Server Express (`.\SQLEXPRESS`)
- **Kimlik Doğrulama:** ASP.NET Core Identity
- **Arayüz:** Razor Views, Bootstrap 5, Bootstrap Icons, jQuery Validation (Türkçe virgül-ondalık uyumlu)
- **Test:** xUnit (`BatchBuy.Tests`)

---

## Kurulum ve Çalıştırma

### Ön Koşullar
- .NET 10 SDK (`10.0.x`)
- SQL Server Express (yerel instance, örn. `.\SQLEXPRESS`)

### Adımlar

1. Bağlantı dizesini `appsettings.Development.json` (veya User Secrets) içinde kendi yerel SQL Server Express instance'ınıza göre kontrol edin:
   ```json
   "ConnectionStrings": {
     "DefaultConnection": "Server=.\\SQLEXPRESS;Database=BatchBuy;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true"
   }
   ```
   *(Gerçek şifre veya gizli anahtarları depoya eklemeyiniz.)*

2. Yerel EF Core aracını geri yükleyin ve veritabanını oluşturun:
   ```powershell
   dotnet tool restore
   dotnet tool run dotnet-ef database update
   ```

3. Uygulamayı başlatın:
   ```powershell
   dotnet run
   ```
   Geliştirme ortamında başlangıçta `DbInitializer` idempotent olarak rolleri, kategorileri, ölçü birimlerini, test hesaplarını ve örnek kampanyaları oluşturur.

---

## Geliştirme Test Hesapları

> **Güvenlik Uyarısı:** Aşağıdaki şifre yalnızca yerel geliştirme ve üniversite demosu içindir. Üretim ortamında kesinlikle kullanılmamalıdır.

Ortak Şifre: `BatchBuy!Dev123`

| Rol | E-posta |
|---|---|
| Yönetici (`Admin`) | `admin@batchbuy.test` |
| Alıcı 1 (Onaylı) | `buyer1@batchbuy.test` |
| Alıcı 2 (Onaylı) | `buyer2@batchbuy.test` |
| Satıcı (Onaylı) | `seller@batchbuy.test` |
| Bekleyen Satıcı | `pendingseller@batchbuy.test` |

---

## Testleri Çalıştırma

```powershell
dotnet test BatchBuy.sln
```

---

## Demo Senaryosu

1. `pendingseller@batchbuy.test` ile giriş yapıp `İşletme Profilim` ekranından doğrulama ve satıcı başvurusu durumunu inceleyin.
2. `admin@batchbuy.test` ile giriş yapıp `Yönetici Paneli` üzerinden işletme doğrulamasını ve satıcı başvurusunu onaylayın.
3. `seller@batchbuy.test` ile giriş yapıp `Satıcı Paneli` → yeni ürün / kampanya oluşturup yayınlayın.
4. `Yönetici Paneli` üzerindeki **DEV Zaman Kaydırma** yardımcısı ile kampanyanın 2. gün / kapanış / sonuçlanma aşamalarına geçişini gösterin.
5. `buyer1@batchbuy.test` ile kampanyaya katılın, `Sepetim` üzerinden rezervasyon veya simülasyon ödeme yapın.
6. Sonuçlanmış `Barista Sütü` kampanyasında `Satıcı Paneli → Siparişler` ekranından kargo bilgisi girin.
7. `buyer1@batchbuy.test` ile `Alıcı Paneli` üzerinden teslimatı onaylayın ve Cashback durumunun **Tamamlandı** olduğunu gösterin.
8. `Yönetici Paneli` üzerinden `Aktarım Bekleyen` satıcı ödemesini aktarın ve `Audit Log` ile `Bildirimler` ekranlarını inceleyin.

## Veritabanı Yedekleme ve Geri Yükleme (SQL Server)

> Yedek dosyaları **kesinlikle `wwwroot` içinde saklanmamalıdır**. Aşağıdaki adımlar ayrı bir test veritabanında doğrulama içindir.

1. **Yedek alma (mevcut yedeğin üzerine yazmadan, zaman damgalı):**
   ```sql
   BACKUP DATABASE [BatchBuy]
   TO DISK = N'D:\Backups\BatchBuy\BatchBuy_20261224.bak'
   WITH CHECKSUM, INIT = 0, NAME = N'BatchBuy Full Backup';
   ```
2. **Ayrı bir veritabanına geri yükleme (doğrulama):**
   ```sql
   RESTORE VERIFYONLY FROM DISK = N'D:\Backups\BatchBuy\BatchBuy_20261224.bak' WITH CHECKSUM;
   ```
3. **Üretim (Production) yapılandırması:**
   - `DefaultConnection` yalnızca ortam değişkeni veya güvenli secret store üzerinden verilmelidir.
   - Şifreli bağlantı için `Encrypt=True;TrustServerCertificate=False;` kullanılmalıdır.
   - Çalışma zamanı veritabanı kullanıcısına gereksiz `sa` / `sysadmin` yetkisi verilmemelidir.
   - `Payments:AllowTestPayments` üretimde `false` olmalıdır.

## Demo Video Bağlantısı

- Demo Video: `[YouTube URL buraya eklenecek]`
