# BatchBuy Product & Technical Decisions Log (`DECISIONS.md`)

Dokumen ini mencatat keputusan produk, arsitektur, UI/UX, dan database pada proyek **BatchBuy**.  
**Aturan:** Pengguna adalah **Product Owner**. Tidak ada keputusan yang telah disetujui boleh diubah secara diam-diam tanpa persetujuan baru.

---

## Keputusan yang Telah Disetujui

| ID | Tanggal | Kebutuhan / Topik | Rekomendasi Antigravity | Keputusan Product Owner | Status |
|---|---|---|---|---|---|
| `DEC-001` | 2026-12-23 | Target framework & struktur proyek | Gunakan langsung proyek `net10.0` di `MVC\BatchBuy` + `BatchBuy.Tests` & `BatchBuy.sln` tanpa duplikasi. | Disetujui | Implemented |
| `DEC-002` | 2026-12-23 | Database utama | SQL Server 2025 Express (`.\SQLEXPRESS`) + EF Core 10 Code First. | Disetujui | Implemented |
| `DEC-003` | 2026-12-24 | Arah visual marketplace | Tata letak marketplace padat & bersih bergaya e-commerce dengan palet `#EE4D2D` & fitur B2B BatchBuy. | Disetujui | Implemented |
| `DEC-004` | 2026-12-24 | Aset gambar kampanye | Gambar kampanye selalu dari `ProductImage` produk terkait (demo di `wwwroot/images/products/`, upload di `wwwroot/uploads/products/`). | Disetujui | Implemented |
| `DEC-005` | 2026-12-24 | Bahasa profesional & kejujuran pembayaran | Hapus istilah akademik; `Test Ödemesi` hanya di `Development`; kunci pembayaran palsu di `Production`. | Disetujui | Implemented |
| `DEC-006` | 2026-12-24 | Alasan keputusan Admin (`Reason`) | `Onayla` & `Aktifleştir` opsional (`AdminActionLog.Reason` nullable); `Reddet`, `Ek Bilgi Gerekli`, `Askıya Al` wajib. | Disetujui | Implemented |
| `DEC-007` | 2026-12-24 | Status `OrderStatus.Packed` (`Paketlendi`) & urutan fulfillment | Tambah `Packed` + `PackedAtUtc` dan kunci urutan `Paid → Processing → Packed → Shipped → Delivered → Completed`. | Disetujui ("selesaikan, saya setuju") | Implemented |
| `DEC-008` | 2026-12-24 | Tabel `OrderStatusHistory` | Buat tabel riwayat status ringan untuk timeline pesanan pelanggan & audit Admin. | Disetujui ("selesaikan, saya setuju") | Implemented |
| `DEC-009` | 2026-12-24 | Detail pesanan pelanggan, tab filter status, `Gönderim Tarihi`, salin resi | Tambahkan `/Buyer/OrderDetails/{id}`, tab status di Alıcı & Satıcı Paneli, input tanggal kirim, tombol copy resi. | Disetujui ("selesaikan, saya setuju") | Implemented |
| `DEC-010` | 2026-12-24 | Cakupan EF Core kuliah | Tambah Data Annotations di `Models/`, `.AsNoTracking()` di query baca, & endpoint AJAX POST status toggle di Admin (tanpa `HasData` yang berisiko konflik ID). | Disetujui ("selesaikan, saya setuju") | Implemented |
| `DEC-011` | 2026-12-24 | Aturan auto-complete 7 hari | Pertahankan auto-complete 7 hari (dengan proteksi itiraz) + info jelas di UI pembeli. | Disetujui ("selesaikan, saya setuju") | Implemented |
| `DEC-012` | 2026-12-24 | Logo navbar transparan | Bersihkan background putih menjadi PNG transparan + varian putih untuk navbar oranye tanpa kotak putih. | Disetujui ("udah") | Implemented |
| `DEC-013` | 2026-12-24 | SQL Server integration test (`BatchBuy_Tests`) & uji Backup/Restore | Buat integration/concurrency test di `BatchBuy_Tests` dan verifikasi nyata backup/restore SQL Server. | Disetujui ("selesaikan, saya setuju") | Implemented |

---

## Temuan & Rekomendasi UX/UI Baru dari Phase 2 (Menunggu Persetujuan untuk Eksekusi Phase 3)

| ID | Temuan Hasil Inspeksi View | Klasifikasi | Usulan Perbaikan di Phase 3 (UI Correction) | Status |
|---|---|---|---|---|
| `DEC-014` | **Navbar & Mobile Reachability:** (1) Ikon `Sepetim` belum menampilkan badge jumlah item aktif; (2) `sp-hot-links` di bawah kotak cari membuat titik tengah vertikal kotak cari sedikit bergeser dibanding Logo & Cart; (3) Link `Nasıl Çalışır?` & `Kurumsal Çözümler` tersembunyi di layar HP (`<576px`). | **Recommended** | Tambahkan badge jumlah item keranjang, pisahkan baris `sp-hot-links` agar Logo + Search + Cart sejajar presisi di sumbu tengah horizontal, dan tampilkan akses menu ringkas di mobile. | Implemented (Phase 3) |
| `DEC-015` | **Kebersihan UI & Antislop `R-02`:** (1) Partial `_SimulationNotice` (`Test Ortamı`) masih tampil di 5 halaman biasa (`Profile`, `Campaign/Details`, `Cart`, `Buyer`, `Seller`); (2) Karakter em dash (`—`) masih tersebar di judul pesanan & alamat pada beberapa Razor View. | **Required** | Hapus `_SimulationNotice` dari halaman biasa (sisakan hanya di `Checkout/Pay` & keterangan payout `Admin`), dan ganti seluruh em dash (`—`) di UI menjadi pemisah bersih (`•` atau `:`). | Implemented (Phase 3) |
| `DEC-016` | **Celah UX Alıcı, Satıcı & Admin:** (1) Di `Alıcı Paneli`, fitur **ubah jumlah reservasi** (`UpdateBookingQuantity`) sudah ada di backend tapi **belum ada form inputnya di layar**; (2) Di `Satıcı → Yeni Kampanya`, jika penjual belum punya produk, dropdown kosong tanpa arahan ke `Ürünlerim`; (3) Penjual belum punya tombol edit deskripsi kampanye setelah publish; (4) Di `Admin → Satıcı Başvuruları`, status verifikasi bisnis pemohon belum ditampilkan berdampingan. | **Required** | Tambahkan form ringkas edit kuantitas reservasi di `Alıcı Paneli`, empty-state arahkan ke `Ürünlerim` saat produk 0, edit deskripsi kampanye aktif untuk penjual, dan badge status verifikasi bisnis di kartu `Satıcı Başvuruları` Admin. | Implemented (Phase 3) |
| `DEC-017` | **Split Registrasi v5.0 (`Alıcı` / `Satıcı`):** Pisahkan halaman daftar menjadi pilihan tujuan akun (`/Account/Register`), registrasi pembeli pribadi (`/Account/RegisterBuyer` tanpa wajib `BusinessProfile` di awal; tetap wajib verifikasi bisnis sebelum reservasi/bayar), dan registrasi penjual lengkap (`/Account/RegisterSeller` dengan `Pending` verification & `Pending` `SellerApplication` + halaman status `/Account/SellerApplicationStatus`). | **Required** | Gunakan skema `ApplicationUser.BusinessProfile` yang sudah nullable (**0 migrasi DB baru**), tambah `İşletme Bilgilerini Tamamla` di `Business/Profile`, `Cart/Index`, dan `Campaign/Details`. | Disetujui ("gas") | Superseded by `DEC-018` |
| `DEC-018` | **Post-Registration Onboarding & Account Completion (3 Tahap):** (1) Pilih `Alıcı` / `Satıcı`; (2) Daftar cepat (`Ad`, `Soyad`, `E-posta`, `Şifre`, `Şifre Tekrarı`, `Telefon` opsional); (3) `/Account/CompleteRegistration` dinamis & resumable (`NotStarted`/`InProgress`/`Completed`) dengan prefill data pribadi, foto profil opsional (avatar publik GUID di `wwwroot/uploads/avatars/`, maks 2 MB), info bisnis tanpa `VKN`/`TCKN`/`Vergi Dairesi`/dokumen wajib, alamat terstruktur (reuse `StreetLine`, `FullAddress` opsional sebagai detail tambahan), dan 1 field bebas `Satmak İstediğiniz Ürünler` untuk `Satıcı`. Keduanya tetap wajib `VerificationStatus = Pending` setelah onboarding. | **Required** | Migrasi non-destruktif `AddPostRegistrationOnboardingFields` (kolom `TaxNumber` tetap ada tetapi nullable, akun lama di-backfill `Completed`, akun baru `NotStarted`). Tab manajemen profil: `Profilim`, `İşletme Bilgilerim`, `Adreslerim`, `Satış Bilgilerim`. | Disetujui | Implemented (branch `simulate-condition`, staged) |
