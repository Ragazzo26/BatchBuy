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
