# BatchBuy Progress Log

Project: **BatchBuy** (B2B Collective Group-Buying Marketplace)  
Stack: ASP.NET Core MVC, `.NET 10 LTS`, EF Core 10, SQL Server 2025 Express (`.\SQLEXPRESS`), Bootstrap 5 + Bootstrap Icons  
Root Folder: `C:\Users\Muhammad Gavin R\MVC\BatchBuy`

## Phase Status

- **Phase 0: Environment Inspection** — `[Tested]`
  - .NET SDK `10.0.404` (`net10.0`, runtime `10.0.15`), SQL Server 2025 Express (`.\SQLEXPRESS`), Git `2.54.0.windows.1`.
  - Existing MVC project `BatchBuy.csproj` used directly without moving or duplicating files.
- **Phase 1: Solution & Foundation** — `[Tested]`
  - Git initialized, `.gitignore` added, `BatchBuy.sln` and `BatchBuy.Tests` created.
  - EF Core `10.0.16` packages (`SqlServer`, `Design`, `Identity.EntityFrameworkCore`) and local `dotnet-ef 10.0.16` installed.
  - Full domain enums, Turkish label helper, `TurkeyTimeHelper`, `CurrencyHelper`, `TurkishDecimalModelBinder`, `ApplicationDbContext` (with filtered unique index `[Status] <> N'Cancelled' AND [Status] <> N'Expired'`).
  - Migration `20261223202556_InitialCreate` generated and applied to `.\SQLEXPRESS` database `BatchBuy`.
- **Phase 2: Authentication, Business Profile & Verification** — `[Implemented]`
  - `AccountController` (Login, Register with Buyer / BuyerAndSeller intent, Logout, AccessDenied).
  - `BusinessController` (Profile update, multiple delivery addresses, private document upload, Seller application).
  - `FileController` (authorized serving for verification docs and dispute attachments outside `wwwroot`).
- **Phase 3: Categories, Units, Products & Images** — `[Implemented]`
  - Admin category/unit creation and product activation/deactivation moderation.
  - Seller product CRUD and validated image upload (`wwwroot/uploads/products/`).
- **Phase 4: Campaigns, Tiers, Lifecycle & Scheduler** — `[Implemented]`
  - Seller campaign creation with 1–3 discount tiers, validation, Draft → Scheduled/Active publishing, cancellation.
  - `CampaignLifecycleService` (idempotent transitions, Day 2, expiry, close, settlement, cashback, 7-day auto-complete) + `CampaignSchedulerHostedService`.
  - Development-only time-shift helper in `AdminController`.
- **Phase 5: Public Marketplace & Informational Pages** — `[Implemented]`
  - Homepage, Categories, HowItWorks, Corporate inquiry form, Campaign list (search/filter/sort) & Details.
- **Phase 6: Cart, Bookings, Checkout, Payment & Notifications** — `[Implemented]`
  - Multi-campaign `CartController`, `CheckoutController` (simulated success/failure payment), `OrderPaymentService` (transaction-safe with RowVersion), `NotificationController`.
- **Phase 7: Settlement, Cashback & Refunds** — `[Implemented]`
  - Equal final discount settlement, `CashbackTransaction` creation/completion, campaign cancellation full refunds, double-payment safety.
- **Phase 8: Seller Fulfillment & Shipment Tracking** — `[Implemented]`
  - Seller orders post-settlement, `Processing` → `Shipped`, manual carrier/tracking entry, buyer delivery confirmation, 7-day auto-complete.
- **Phase 9: Admin Panel, Disputes, Releases & Audit** — `[Implemented]`
  - Admin dashboard with verification & seller queues, product moderation, campaign management, payment release queue, dispute resolution (Release/Full/Partial), account suspension/reactivation, corporate inquiries, immutable `AdminActionLog`.
- **Phase 10: Verification & Handoff** — `[Tested]`
  - Unit tests in `BatchBuy.Tests/DomainRulesTests.cs` and Turkish `README.md` added.
  - `dotnet build BatchBuy.sln`: **0 Warnings, 0 Errors**.
  - `dotnet test BatchBuy.sln`: **19/19 Passed** (2.3s).
  - SQL Server migration `20261223202556_InitialCreate` applied to `.\SQLEXPRESS` database `BatchBuy`.
- **Visual Assets Upgrade (E-commerce Media)** — `[Tested]`
  - 30 visual assets stored locally in `wwwroot/images/` (`banners/`, `categories/`, `products/`, `general/`, `illustrations/`).
  - 14 original studio/editorial photos generated via `image-generator` (remaining 5 images reused matching category studio photos / crisp SVG placeholders after hitting image model 429 quota).
  - `ImageHelper.cs` separates static demo assets (`demo/` → `/images/products/`) from user uploads (`/uploads/products/`).
  - `DbInitializer.cs` idempotently seeds 12 distinct products (2 per category) with `ProductImage` rows and populated campaigns.
  - Integrated consistently across Homepage, Categories, How It Works, Corporate, Campaign List/Details (with thumbnail gallery), Cart, Checkout, Buyer, Seller, and empty states.
  - Release build verified: **0 Warnings, 0 Errors**.
- **Professionalization, Admin UI Fix & Security Hardening** — `[Tested]`
  - Fixed `Hesabım` dropdown white-on-white invisible items (root cause: `.sp-topbar a` rule overriding `.dropdown-item` color) and added `z-index: 1085`.
  - Fixed stretched `Satıcı Başvuruları` panel by switching to `align-items-start` and natural panel heights.
  - Added centralized BatchBuy logo (`wwwroot/images/general/batchbuy-logo.png` via `ImageHelper.BrandLogoUrl`) across Navbar, Footer, Favicon, Login, and Register.
  - Added clickable Admin KPI cards with concise Turkish descriptions, anchor links, and confirmation dialogs for irreversible actions.
  - Removed all `Akademik Simülasyon` / `Simülasyon` wording across `Views/`, `Controllers/`, and `Services/`.
  - Implemented environment-aware payment lock (`appsettings.Production.json`: `Payments:AllowTestPayments=false`, enforced server-side in `CheckoutController.Simulate`).
  - Added security response headers (CSP, X-Content-Type-Options, X-Frame-Options, Referrer-Policy, Permissions-Policy), rate limiting (`sensitive` policy), and `CookieSecurePolicy.Always` in Production.
  - Documented SQL Server backup/restore/verification and Production encrypted connection requirements in `README.md`.
  - Release build & tests verified: **0 Warnings, 0 Errors, 19/19 Passed (111 ms)**.
- **UI Refinement, DESIGN.md & Admin Approval Reasons** — `[Tested]`
  - Created `DESIGN.md` defining BatchBuy's marketplace direction (`ENERGY 2 / RHYTHM 2 / MOTION 1`).
  - Fixed homepage hero 2:1 flush grid alignment (`sp-hero-grid`), equal-height right stacked banners, and removed decorative arrows (`→`).
  - Rebuilt `Views/Home/HowItWorks.cshtml` with standardized 4-column illustration frames (`128×104`), equal-height step cards, flattened `Cashback` vs `İade` comparison cards (removed nested boxes), and removed the `Test Ortamı` banner from the informational page.
  - Updated `AdminActionLog.Reason` to nullable (`20261223233040_MakeAdminActionLogReasonNullable` applied cleanly to `.\SQLEXPRESS`).
  - Enforced conditional Admin reason validation: optional for `Onayla` / `Reactivate`, required for `Reddet` / `Ek Bilgi Gerekli` / `Suspend` (both client JS and server-side).
- **Controlled Workflow Phase 1–3 (EF Coverage Audit, Design Review & UI Corrections)** — `[Tested]`
  - Created `EF_CORE_COURSE_COVERAGE.md` and `DECISIONS.md`; refined `DESIGN.md`.
  - Aligned Navbar Logo + Search Box + Cart Icon on a shared horizontal midline, added live cart item badge, and made all public links accessible on mobile (`390px`).
  - Removed `_SimulationNotice` (`Test Ortamı`) banners from ordinary browsing/profile/dashboard pages (kept discreetly on `Checkout/Pay`), and eliminated 100% of em dashes (`—`) across all Razor Views (Antislop `R-02`).
  - Added inline booking quantity update form + plain-Turkish "waiting for campaign close" message in `Alıcı Paneli`, 0-product onboarding guide in `Satıcı → Yeni Kampanya`, inline campaign description editor (`UpdateCampaignDescription`), and side-by-side business verification badge inside `Admin → Satıcı Başvuruları`.
  - Release build verified: **0 Warnings, 0 Errors**.
- **Controlled Workflow Phase 4–8 (EF Core Complete, Order Timeline, Fulfillment, Integration Tests & Backup Verify)** — `[Tested]`
  - Added `OrderStatus.Packed` (`Paketlendi`), `CampaignOrder.PackedAtUtc`, and `OrderStatusHistory` entity via non-destructive migration `20261223234920_AddPackedStatusAndOrderHistory` (applied cleanly to `.\SQLEXPRESS` `BatchBuy` and `BatchBuy_Tests`).
  - Added Data Annotations (`[Key]`, `[Required]`, `[StringLength]`) on key `Models/` entities, `.AsNoTracking()` on public read queries, and AJAX POST JSON endpoint `AdminController.ToggleFeaturedAjax` (anti-forgery protected).
  - Enforced strict sequential Seller fulfillment (`Paid → Processing → Packed → Shipped`) with `MarkPacked`, manual `Gönderim Tarihi` (`shippedDate`), `OrderStatusHistory` logging, and status tabs in `Views/Seller/Orders.cshtml`.
  - Added `BuyerController.OrderDetails` (`/Buyer/OrderDetails/{id}`) with visual step timeline, chronological status history, copy tracking number button, 7-day auto-complete notice, and status filter tabs in `Views/Buyer/Index.cshtml`.
  - Added `BatchBuy.Tests/SqlServerIntegrationTests.cs` running on dedicated SQL Server Express database `BatchBuy_Tests`.
  - Release build & tests verified: **0 Warnings, 0 Errors, 20/20 Passed** (19 unit + 1 SQL Server integration test).
  - Real SQL Server `BACKUP DATABASE` + `RESTORE VERIFYONLY WITH CHECKSUM` executed to SQL Express Backup directory (outside `wwwroot`).
