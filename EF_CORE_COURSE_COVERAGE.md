# Entity Framework Core Course Coverage (`WebTabanlıProgDersNotu.pdf` — Dr. Erdal Özdoğan)

Dokumen ini memetakan setiap topik **Entity Framework Core** dari modul kuliah *Web Tabanlı Programlama* (Dr. Erdal Özdoğan) terhadap implementasi nyata di proyek **BatchBuy**, tanpa membuat kode contoh kelas yang terpisah dari bisnis aplikasi.

> **Status penilaian jujur:** Hanya fitur yang benar-benar ada di kode saat ini yang ditandai **Implemented**. Topik yang belum ada di kode ditandai **Planned (Pending Approval)** atau **Conceptual Only (By Design)**.

---

## Ringkasan Pemetaan Materi Kuliah

| # | Topik Materi Kuliah | Status di BatchBuy | Bukti File / Entitas / Migrasi | Catatan Teknis |
|---|---|---|---|---|
| 3.1 | **ORM, Entity-to-Table Mapping, Code First vs Database First vs Model First** | **Implemented (Code First)** + **Conceptual Comparison** | `Models/*.cs`, `Data/ApplicationDbContext.cs`, `Migrations/` | BatchBuy memakai **Code First** secara konsisten. Penjelasan perbandingan 3 pendekatan ada di bagian bawah dokumen ini. |
| 3.2 | **EF Core NuGet Packages & CLI (`dotnet-ef`)** | **Implemented** | `BatchBuy.csproj` (`10.0.16`), `dotnet-tools.json` (`dotnet-ef 10.0.16`) | Paket `Microsoft.EntityFrameworkCore.SqlServer`, `Design`, dan `AspNetCore.Identity.EntityFrameworkCore` selaras di versi `10.0.16`. |
| 3.3 | **Entity Classes & Data Annotations (`[Key]`, `[Required]`, `[StringLength]`)** | **Partially Implemented → Planned Enhancement** | Saat ini `[Required]` & `[StringLength]` ada di `ViewModels/*.cs`; konfigurasi tabel ada di Fluent API `ApplicationDbContext.cs` | **Rekomendasi Phase 4:** Tambahkan `[Key]`, `[Required]`, `[StringLength]` langsung pada class `Models/` agar selaras 1:1 dengan materi dosen tanpa mengubah skema DB. |
| 3.4 | **`DbContext`, `DbSet<T>`, `OnModelCreating`, Dependency Injection** | **Implemented** | `Data/ApplicationDbContext.cs` (22 `DbSet<T>`), `Program.cs` (`AddDbContext`) | Tidak memakai kredensial hardcoded di `OnConfiguring`; memakai DI di `Program.cs` + environment configuration. |
| 3.5 | **Code First Database Creation Workflow** | **Implemented** | `Models/*.cs` → `ApplicationDbContext.cs` → `Migrations/` → database `BatchBuy` di `.\SQLEXPRESS` | Terverifikasi aktif di SQL Server 2025 Express (6 kategori, 6 satuan, 12 produk, 10 kampanye, 4 pesanan). |
| 3.6 | **Migrations (`migrations add`, `database update`, Snapshot)** | **Implemented** | `20261223202556_InitialCreate`, `20261223233040_MakeAdminActionLogReasonNullable`, `ApplicationDbContextModelSnapshot.cs` | Riwayat migrasi terjaga; tidak pernah melakukan drop/reset database. |
| 3.7 | **Seed Data (`OnModelCreating` / `HasData` vs Initializer)** | **Implemented via `DbInitializer`** (`HasData` Conceptual/Optional) | `Data/DbInitializer.cs` (dipanggil hanya saat `IsDevelopment()`) | Seeding kategori, satuan, akun demo, produk, dan kampanye berjalan idempoten lewat `DbInitializer.SeedAsync`. Lihat catatan risiko `HasData` di bawah. |
| 3.8 | **CRUD Operations (`Add`, `Find`, `ToList`, `Update`, `Remove`, `SaveChangesAsync`)** | **Implemented** | `Services/OrderPaymentService.cs`, `DisputeRefundService.cs`, `NotificationService.cs`, `Controllers/SellerController.cs`, `CartController.cs` | Create, Read, Update dipakai penuh; `Remove` dipakai pada `CartItem`, sedangkan data transaksi/akun memakai soft-deactivation (`IsActive`) demi menjaga histori finansial. |
| 3.9 | **LINQ, Dynamic Filtering (`AsQueryable`), `AsNoTracking`** | **Partially Implemented → Planned Enhancement** | `CampaignController.cs` (`AsQueryable` filter search/category/supplier/sort), `HomeController.cs`, `AdminController.cs` | `Where`, `OrderBy`, `OrderByDescending`, `Select`, `FirstOrDefaultAsync`, `AnyAsync`, `CountAsync` sudah aktif. **Rekomendasi Phase 4:** Tambahkan `.AsNoTracking()` pada query baca murni. |
| 3.10 | **Relationships & Navigation Properties (1-N, 1-1, FK, DeleteBehavior)** | **Implemented** | `Models/*.cs`, `ApplicationDbContext.cs` (`DeleteBehavior.Restrict` / `Cascade` pada tiers) | Relasi `BusinessProfile`→`BusinessAddress`, `ProductCategory`→`Product`→`ProductImage`, `Campaign`→`CampaignDiscountTier`/`CampaignOrder`→`Payment`/`Shipment`/`Dispute`. |
| 3.11 | **Eager Loading Related Entities (`.Include`, `.ThenInclude`)** | **Implemented** | `HomeController.cs`, `CampaignController.cs`, `BuyerController.cs`, `SellerController.cs`, `CampaignLifecycleService.cs` | Memuat kategori, gambar produk, profil pemasok, pembayaran, pengiriman, cashback, dan sengketa sesuai kebutuhan tampilan. |
| 3.12 | **Form Submission, ViewModel Mapping, Anti-Forgery & PRG** | **Implemented** | `AccountController.cs`, `HomeController.Corporate`, `BusinessController.cs`, `Views/**/*.cshtml` | Memakai Tag Helpers, `[ValidateAntiForgeryToken]`, ViewModel validasi server, mapping eksplisit ke entity, dan pola Post-Redirect-Get. |
| 3.13 | **Filtering & Status Update via AJAX (JSON + Anti-Forgery)** | **Not Yet Implemented → Planned (Phase 4)** | Saat ini `ToggleFeatured` & `ToggleProductActive` di `AdminController.cs` masih memakai form POST penuh | **Rekomendasi Phase 4:** Tambahkan endpoint POST AJAX ber-otorisasi + anti-forgery yang mengembalikan JSON untuk toggle status `IsActive` / `IsFeatured` tanpa reload halaman. |
| 3.14 | **File Upload (`IFormFile`, `multipart/form-data`) & DB Path Persistence** | **Implemented (Hardened)** | `Services/FileStorageService.cs`, `Models/ProductImage`, `VerificationDocument`, `DisputeAttachment`, `FileController.cs` | Validasi ekstensi, MIME, magic bytes (signature file), batas ukuran (5 MB gambar / 10 MB dokumen), penamaan GUID acak, dan penyimpanan dokumen privat di `App_Data/uploads/documents/` (di luar `wwwroot`). |
| 3.15 | **Image Details, Gallery & Safe Fallback** | **Implemented** | `Helpers/ImageHelper.cs`, `Views/Campaign/Details.cshtml`, `Views/Shared/_CampaignCard.cshtml` | Galeri thumbnail produk di halaman detail kampanye + fallback visual kategori jika gambar kosong. |
| 3.16 | **EF-Backed Authentication & Authorization (Identity, Roles, Claims, Cookies)** | **Implemented** | `Models/ApplicationUser.cs`, `Program.cs`, `AccountController.cs`, `AdminController.cs`, `FileController.cs` | Menggunakan ASP.NET Core Identity + password hashing aman (bukan plain-text), cookie `HttpOnly`, lockout, role `Buyer`/`Seller`/`Admin`, cek kepemilikan data, dan pencabutan sesi akun `IsActive = false`. |
| 3.17 | **SQLite Provider & Database Provider Architecture** | **Conceptual Only (By Design)** | Dijelaskan di bagian bawah dokumen ini | Sesuai aturan proyek, BatchBuy tetap menggunakan **SQL Server Express** penuh (mendukung `RowVersion`, filtered unique index, dan transaksi konkuren). |
| 3.18 | **Asynchronous EF Core Operations (`Async`/`Await`)** | **Implemented** | Seluruh `Services/*.cs` dan `Controllers/*.cs` | Konsisten memakai `ToListAsync`, `FirstOrDefaultAsync`, `AnyAsync`, `CountAsync`, `MigrateAsync`, dan `SaveChangesAsync`. |

---

## Penjelasan Konseptual Materi Kuliah

### 1. Mengapa BatchBuy Memilih **Code First** (dibanding Database First & Model First)
- **Code First (Dipilih untuk BatchBuy):** Developer mendefinisikan class C# (`Models/*.cs`) dan konfigurasi `ApplicationDbContext` terlebih dahulu, lalu EF Core menghasilkan skema SQL Server melalui **Migrations**. Pendekatan ini paling cocok untuk proyek tim modern karena perubahan skema terlacak rapi di Git, mendukung aturan domain C# yang kaya, dan terintegrasi langsung dengan ASP.NET Core Identity.
- **Database First:** Skema tabel dibuat lebih dulu di SQL Server (mis. lewat SSMS), lalu class C# dan `DbContext` di-*scaffold* otomatis (`dotnet ef dbcontext scaffold`). Cocok saat bekerja di atas database legacy perusahaan yang sudah ada puluhan tahun, namun kurang fleksibel untuk iterasi model domain baru.
- **Model First:** Menggunakan perancang diagram visual (EDMX designer di EF klasik) untuk menggambar entitas dan relasi, lalu men-generate database dan kode. Di era **EF Core modern (.NET 8/9/10)**, EDMX designer sudah tidak didukung secara bawaan dan digantikan oleh Code First + Fluent API.

### 2. Perbandingan `HasData` di `OnModelCreating` vs `DbInitializer`
- **`modelBuilder.Entity<T>().HasData(...)`:** Menyimpan data awal statis (dengan Primary Key eksplisit) langsung ke dalam file *Migration*. Cocok untuk tabel referensi murni yang tidak pernah diubah user. Namun jika tabel `ProductCategories` dan `MeasurementUnits` di database `BatchBuy` **sudah terisi data** dari `DbInitializer`, menambahkan `HasData` belakangan akan menghasilkan perintah `INSERT` dengan ID eksplisit yang bisa bentrok dengan baris yang sudah ada.
- **`DbInitializer` Asynchronous (Dipakai di BatchBuy):** Mengecek apakah data sudah ada (`AnyAsync`) sebelum menambahkannya, mendukung pembuatan akun lewat `UserManager<ApplicationUser>` (hash password Identity & assignment Role yang tidak bisa dilakukan dengan aman lewat `HasData`), dan hanya dijalankan pada environment `Development`.

### 3. Konsep Database Provider: **SQL Server Express** vs **SQLite**
- EF Core memisahkan logika ORM dari mesin database melalui arsitektur **Provider** (`UseSqlServer(...)` vs `UseSqlite("Data Source=app.db")`).
- Materi lampiran kuliah memperkenalkan **SQLite** sebagai database berbasis satu file lokal yang ringan untuk latihan dasar.
- **BatchBuy memilih SQL Server Express** karena marketplace B2B membutuhkan fitur relasional tingkat produksi yang krusial bagi aturan bisnis BatchBuy:
  1. Konkurensi optimis berbasis token biner **`rowversion` (`IsRowVersion()`)** saat beberapa pembeli membayar bersamaan.
  2. **Filtered Unique Index** (`[Status] <> N'Cancelled' AND [Status] <> N'Expired'`) pada `(BusinessProfileId, CampaignId)`.
  3. Isolasi transaksi multi-koneksi yang stabil untuk perhitungan stok, kuota pembeli (`BuyerCap`), *settlement*, dan *cashback*.
