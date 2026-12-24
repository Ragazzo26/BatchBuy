# BatchBuy: B2B Toplu Satın Alma Pazaryeri

**BatchBuy**, kafe, restoran, fırın, KOBİ ve kurumsal işletmelerin süreli toplu satın alma kampanyalarında bir araya gelerek daha avantajlı birim fiyatlara ulaşmasını sağlayan **ASP.NET Core MVC (.NET 10 LTS)** tabanlı bir B2B pazaryeri uygulamasıdır.

> **Ödeme ve Doğrulama Bilgilendirmesi:** Gerçek bir ödeme sağlayıcısı entegre edilene kadar çevrim içi tahsilat işlemleri yalnızca geliştirme ortamında test amaçlı çalışır ve üretim (`Production`) ortamında kilitlidir. Uygulama gerçek kart bilgisi toplamaz ve banka transferi veya e-Devlet/GİB entegrasyonu içermez.

---

## Temel Özellikler

- **Kimlik Doğrulama & Ayrı Kayıt Akışları:** ASP.NET Core Identity ile `Buyer`, `Seller`, `Admin` rolleri, `Beni Hatırla`, hesap kilitleme, hesap askıya alma ve yeniden aktifleştirme.
  - `/Account/Register`: Hesap türü seçimi (`Alıcı` / `Satıcı`).
  - `/Account/RegisterBuyer`: Yalnızca kişisel bilgilerle hızlı alıcı kaydı (işletme profili rezervasyon veya ödeme öncesinde tamamlanır).
  - `/Account/RegisterSeller`: Hesap bilgileri, işletme profili ve satıcı başvurusu (isteğe bağlı özel belge yükleme dahil). Satış yetkisi yönetici onayları sonrası verilir.
- **İşletme Profili & Doğrulama:** VKN (10 hane) / TCKN (11 hane) format kontrolü, birden fazla teslimat adresi ve özel belge yükleme (`App_Data/uploads/documents/`, `wwwroot` dışında).
- **Ürün ve Katalog Yönetimi:** Yönetici tarafından yönetilen kategoriler ve ölçü birimleri, satıcı ürün ekleme ve güvenli görsel yükleme (magic-byte + boyut kontrolü).
- **Kampanya Yaşam Döngüsü:** `Taslak` → `Planlandı` → `Aktif` → `Kapandı` → `Sonuçlandı` (`İptal Edildi` desteği), 1 ila 5 indirim kademesi, yayın sonrası alan kilitleme ve arka plan zamanlayıcısı (`CampaignSchedulerHostedService`).
- **Global Zaman Çizelgesi:**
  - 1. Gün (0 ila 24 saat): Ücretsiz rezervasyon veya doğrudan ödeme.
  - 2. Gün (24 ila 48 saat): Mevcut rezervasyonlar ödenebilir; yeni alıcılar doğrudan öder.
  - 48 saat sonrası: Ödenmemiş rezervasyonlar sona erer, yalnızca doğrudan ödeme kabul edilir.
  - Son 30/60 dk: Son dakika penceresi.
- **Eşit Nihai İndirim & Cashback:** Kampanya kapandığında tüm ödenmiş alıcılar aynı nihai indirim oranını alır. Aradaki fark **Cashback** olarak tanımlanır (`Cashback` ve `İade` ayrı kavramlardır ve çifte ödeme engellenir).
- **Sepetim & Ödeme Kontrolü:** Çoklu kampanya sepeti, `RowVersion` ve veritabanı işlemi ile stok ve alıcı limiti güvenliği. Geliştirme ortamında test ödemesi desteklenir; üretim ortamında ödeme onayı sunucu tarafında devre dışıdır.
- **Sipariş Karşılama & Kargo:** Sıralı sipariş takibi (`Ödendi` → `Hazırlanıyor` → `Paketlendi` → `Kargolandı` → `Teslim Edildi` → `Tamamlandı`), `OrderStatusHistory` zaman çizelgesi, manuel kargo takip girişi, alıcı teslimat onayı ve 7 gün sonra otomatik tamamlama.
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
- **Test:** xUnit (`BatchBuy.Tests`, birim ve SQL Server entegrasyon testleri)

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

2. Geliştirme ortamı yönetici hesabını **User Secrets** üzerinden tanımlayın (kaynak koda şifre yazılmaz):
   ```powershell
   dotnet user-secrets set "DevAdmin:Email" "yonetici@ornek.com"
   dotnet user-secrets set "DevAdmin:Password" "<guclu-yerel-sifre>"
   ```

3. Yerel EF Core aracını geri yükleyin ve veritabanını oluşturun:
   ```powershell
   dotnet tool restore
   dotnet tool run dotnet-ef database update
   ```

4. Uygulamayı başlatın:
   ```powershell
   dotnet run
   ```
   Başlangıçta `DbInitializer` yalnızca kanonik rolleri (`Admin`, `Buyer`, `Seller`) ve geliştirme ortamında User Secrets tanımlıysa tek bir `Admin` hesabını oluşturur. Otomatik örnek/dummy veri eklemesi yapılmaz.

---

## Testleri Çalıştırma

```powershell
dotnet test BatchBuy.sln -c Release
```

`SqlServerIntegrationTests` ayrı bir `BatchBuy_Tests` veritabanında çalışır ve geliştirme veritabanını değiştirmez.

---

## Veritabanı Yedekleme ve Geri Yükleme (SQL Server)

> Yedek dosyaları **kesinlikle `wwwroot` içinde saklanmamalıdır**. Aşağıdaki adımlar doğrulama içindir.

1. **Yedek alma (zaman damgalı):**
   ```sql
   BACKUP DATABASE [BatchBuy]
   TO DISK = N'D:\Backups\BatchBuy\BatchBuy_20261224.bak'
   WITH CHECKSUM, NAME = N'BatchBuy Full Backup';
   ```
2. **Yedek bütünlüğünü doğrulama:**
   ```sql
   RESTORE VERIFYONLY FROM DISK = N'D:\Backups\BatchBuy\BatchBuy_20261224.bak' WITH CHECKSUM;
   ```
3. **Üretim (Production) yapılandırması:**
   - `DefaultConnection` yalnızca ortam değişkeni veya güvenli secret store üzerinden verilmelidir.
   - Şifreli bağlantı için `Encrypt=True;TrustServerCertificate=False;` kullanılmalıdır.
   - Çalışma zamanı veritabanı kullanıcısına gereksiz `sa` / `sysadmin` yetkisi verilmemelidir.
   - `Payments:AllowTestPayments` üretimde `false` olmalıdır.
