using BatchBuy.Data;
using BatchBuy.Enums;
using BatchBuy.Helpers;
using BatchBuy.Models;
using Microsoft.EntityFrameworkCore;

namespace BatchBuy.Tests;

public class SqlServerIntegrationTests
{
    private const string TestConnectionString =
        "Server=.\\SQLEXPRESS;Database=BatchBuy_Tests;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true";

    private static ApplicationDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlServer(TestConnectionString)
            .Options;
        return new ApplicationDbContext(options);
    }

    [Fact]
    public async Task Migrations_FilteredUniqueIndex_AndOrderStatusHistory_WorkOnSqlServer()
    {
        await using var db = CreateDbContext();
        await db.Database.MigrateAsync();

        var suffix = Guid.NewGuid().ToString("N")[..8];
        var user = new ApplicationUser
        {
            Id = $"test-user-{suffix}",
            UserName = $"test_{suffix}@batchbuy.test",
            NormalizedUserName = $"TEST_{suffix}@BATCHBUY.TEST",
            Email = $"test_{suffix}@batchbuy.test",
            NormalizedEmail = $"TEST_{suffix}@BATCHBUY.TEST",
            FullName = "Integration Test User",
            IsActive = true
        };
        db.Users.Add(user);

        var biz = new BusinessProfile
        {
            UserId = user.Id,
            CompanyName = $"Test Biz {suffix}",
            BusinessType = "Kafe",
            ContactPersonName = "Test Owner",
            BusinessEmail = user.Email,
            BusinessPhone = "02120000000",
            MainAddress = "Test Mah. No:1",
            TaxNumber = "1234567890",
            VerificationStatus = VerificationStatus.Approved
        };
        db.BusinessProfiles.Add(biz);
        await db.SaveChangesAsync();

        var addr = new BusinessAddress
        {
            BusinessProfileId = biz.Id,
            Title = "Test Depo",
            City = "İstanbul",
            District = "Kadıköy",
            StreetLine = "Moda Cad. 1",
            PostalCode = "34710",
            NormalizedKey = CurrencyHelper.NormalizeAddressKey("İstanbul", "Kadıköy", "Moda Cad. 1", "34710"),
            IsDefault = true,
            IsActive = true
        };
        db.BusinessAddresses.Add(addr);

        var category = await db.ProductCategories.FirstOrDefaultAsync();
        if (category is null)
        {
            category = new ProductCategory { Name = "Test Kat", Slug = $"test-kat-{suffix}", IconClass = "bi-box-seam", IsActive = true };
            db.ProductCategories.Add(category);
        }

        var unit = await db.MeasurementUnits.FirstOrDefaultAsync();
        if (unit is null)
        {
            unit = new MeasurementUnit { Name = "Adet", Symbol = $"ad{suffix[..4]}", IsActive = true };
            db.MeasurementUnits.Add(unit);
        }
        await db.SaveChangesAsync();

        var product = new Product
        {
            SellerBusinessProfileId = biz.Id,
            CategoryId = category.Id,
            MeasurementUnitId = unit.Id,
            Name = $"Test Product {suffix}",
            Description = "Integration test product",
            ReferenceUnitPrice = 100m,
            IsActive = true
        };
        db.Products.Add(product);
        await db.SaveChangesAsync();

        var campaign = new Campaign
        {
            SellerBusinessProfileId = biz.Id,
            ProductId = product.Id,
            MeasurementUnitId = unit.Id,
            Title = $"Test Campaign {suffix}",
            Description = "Integration test campaign",
            CampaignUnitPrice = 100m,
            AvailableStock = 100,
            MinPurchaseQuantity = 10,
            BaseDiscount = 5m,
            StartTimeUtc = DateTime.UtcNow.AddHours(-1),
            DurationDays = 4,
            FinalWindowMinutes = 60,
            Status = CampaignStatus.Active
        };
        db.Campaigns.Add(campaign);
        await db.SaveChangesAsync();

        // 1. Create first active order
        var order1 = new CampaignOrder
        {
            CampaignId = campaign.Id,
            BusinessProfileId = biz.Id,
            DeliveryAddressId = addr.Id,
            DeliveryAddressSnapshot = "Test Depo",
            NormalizedDeliveryAddressKey = addr.NormalizedKey,
            Quantity = 10,
            UnitPriceSnapshot = 100m,
            BaseDiscountSnapshot = 5m,
            InitialAmountExpected = 950m,
            InitialAmountPaid = 950m,
            Status = OrderStatus.Packed,
            PackedAtUtc = DateTime.UtcNow
        };
        db.CampaignOrders.Add(order1);
        await db.SaveChangesAsync();

        // 2. Verify OrderStatusHistory persists with Packed enum stored as string
        db.OrderStatusHistories.Add(new OrderStatusHistory
        {
            CampaignOrderId = order1.Id,
            PreviousStatus = OrderStatus.Processing,
            NewStatus = OrderStatus.Packed,
            ChangedByUserId = user.Id,
            ActorRole = "Seller",
            Note = "Integration test packed"
        });
        await db.SaveChangesAsync();

        var loadedHistory = await db.OrderStatusHistories.AsNoTracking()
            .FirstOrDefaultAsync(h => h.CampaignOrderId == order1.Id);
        Assert.NotNull(loadedHistory);
        Assert.Equal(OrderStatus.Packed, loadedHistory!.NewStatus);

        // 3. Filtered unique index MUST block a second active order for same business & campaign
        var dupOrder = new CampaignOrder
        {
            CampaignId = campaign.Id,
            BusinessProfileId = biz.Id,
            DeliveryAddressId = addr.Id,
            DeliveryAddressSnapshot = "Test Depo",
            NormalizedDeliveryAddressKey = addr.NormalizedKey,
            Quantity = 10,
            UnitPriceSnapshot = 100m,
            BaseDiscountSnapshot = 5m,
            InitialAmountExpected = 950m,
            Status = OrderStatus.Reserved
        };
        // 3. Repeat orders for the same business and campaign are allowed (separate Order IDs + Invoices)
        db.CampaignOrders.Add(dupOrder);
        await db.SaveChangesAsync();
        Assert.True(dupOrder.Id > 0);
        Assert.NotEqual(order1.Id, dupOrder.Id);

        // 4. After cancelling order1, rejoining also succeeds
        order1.Status = OrderStatus.Cancelled;
        order1.CancelledAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync();

        var order2 = new CampaignOrder
        {
            CampaignId = campaign.Id,
            BusinessProfileId = biz.Id,
            DeliveryAddressId = addr.Id,
            DeliveryAddressSnapshot = "Test Depo",
            NormalizedDeliveryAddressKey = addr.NormalizedKey,
            Quantity = 10,
            UnitPriceSnapshot = 100m,
            BaseDiscountSnapshot = 5m,
            InitialAmountExpected = 950m,
            Status = OrderStatus.Reserved
        };
        db.CampaignOrders.Add(order2);
        await db.SaveChangesAsync();
        Assert.True(order2.Id > 0);
        Assert.NotEqual(dupOrder.Id, order2.Id);
    }

    [Fact]
    public async Task BuyerUser_CanExistWithoutBusinessProfile_AndAttachLater()
    {
        await using var db = CreateDbContext();
        await db.Database.MigrateAsync();

        var suffix = Guid.NewGuid().ToString("N")[..8];
        var buyer = new ApplicationUser
        {
            Id = $"buyer-only-{suffix}",
            UserName = $"buyer_{suffix}@batchbuy.test",
            NormalizedUserName = $"BUYER_{suffix}@BATCHBUY.TEST",
            Email = $"buyer_{suffix}@batchbuy.test",
            NormalizedEmail = $"BUYER_{suffix}@BATCHBUY.TEST",
            FullName = "Buyer Without Business",
            IsActive = true
        };
        db.Users.Add(buyer);
        await db.SaveChangesAsync();

        var loadedWithoutProfile = await db.Users
            .AsNoTracking()
            .Include(u => u.BusinessProfile)
            .FirstOrDefaultAsync(u => u.Id == buyer.Id);

        Assert.NotNull(loadedWithoutProfile);
        Assert.Null(loadedWithoutProfile!.BusinessProfile);

        var biz = new BusinessProfile
        {
            UserId = buyer.Id,
            CompanyName = $"Later Biz {suffix}",
            BusinessType = "Kafe",
            ContactPersonName = buyer.FullName,
            BusinessEmail = buyer.Email,
            BusinessPhone = "05551112233",
            MainAddress = "Test Cad. No:10",
            TaxNumber = "9876543210",
            VerificationStatus = VerificationStatus.Pending
        };
        db.BusinessProfiles.Add(biz);
        await db.SaveChangesAsync();

        var loadedWithProfile = await db.Users
            .AsNoTracking()
            .Include(u => u.BusinessProfile)
            .FirstOrDefaultAsync(u => u.Id == buyer.Id);

        Assert.NotNull(loadedWithProfile!.BusinessProfile);
        Assert.Equal(VerificationStatus.Pending, loadedWithProfile.BusinessProfile!.VerificationStatus);
    }

    [Fact]
    public async Task ResumableOnboarding_NullableTaxNumber_AndStructuredAddress_PersistCleanly()
    {
        await using var db = CreateDbContext();
        await db.Database.MigrateAsync();

        var suffix = Guid.NewGuid().ToString("N")[..8];
        var user = new ApplicationUser
        {
            Id = $"onb-user-{suffix}",
            UserName = $"onb_{suffix}@batchbuy.test",
            NormalizedUserName = $"ONB_{suffix}@BATCHBUY.TEST",
            Email = $"onb_{suffix}@batchbuy.test",
            NormalizedEmail = $"ONB_{suffix}@BATCHBUY.TEST",
            FirstName = "Ayşe",
            LastName = "Demir",
            FullName = "Ayşe Demir",
            RegistrationIntent = "Seller",
            OnboardingStatus = OnboardingStatus.NotStarted,
            IsActive = true
        };
        db.Users.Add(user);
        await db.SaveChangesAsync();

        // Transition to InProgress with partial BusinessProfile (TaxNumber = null)
        user.OnboardingStatus = OnboardingStatus.InProgress;
        var biz = new BusinessProfile
        {
            UserId = user.Id,
            CompanyName = $"Demir Gıda {suffix}",
            BusinessType = "Gıda Toptancısı",
            ContactPersonName = user.FullName,
            BusinessEmail = user.Email,
            BusinessPhone = "02125551122",
            MainAddress = "Caferağa Mah., Moda Cad., No:12, Kadıköy / İstanbul, 34710",
            TaxNumber = null,
            IntendedProductGroups = "Kahve, çay, ambalaj ürünleri",
            VerificationStatus = VerificationStatus.Pending
        };
        db.BusinessProfiles.Add(biz);
        await db.SaveChangesAsync();

        var addr = new BusinessAddress
        {
            BusinessProfileId = biz.Id,
            Title = "Merkez Depo",
            RecipientName = "Ayşe Demir",
            RecipientPhone = "05551112233",
            City = "İstanbul",
            District = "Kadıköy",
            Neighborhood = "Caferağa Mah.",
            StreetLine = "Moda Cad.",
            BuildingNumber = "12",
            ApartmentOrOfficeNo = "Zemin",
            PostalCode = "34710",
            FullAddress = "Arka yükleme kapısı",
            Directions = "Fırının yanı",
            NormalizedKey = CurrencyHelper.NormalizeAddressKey("İstanbul", "Kadıköy", "Moda Cad.", "34710"),
            IsDefault = true,
            IsActive = true
        };
        db.BusinessAddresses.Add(addr);
        user.OnboardingStatus = OnboardingStatus.Completed;
        user.OnboardingCompletedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync();

        var reloaded = await db.Users
            .AsNoTracking()
            .Include(u => u.BusinessProfile!).ThenInclude(b => b.Addresses)
            .FirstOrDefaultAsync(u => u.Id == user.Id);

        Assert.NotNull(reloaded);
        Assert.Equal(OnboardingStatus.Completed, reloaded!.OnboardingStatus);
        Assert.Null(reloaded.BusinessProfile!.TaxNumber);
        Assert.Equal("Kahve, çay, ambalaj ürünleri", reloaded.BusinessProfile.IntendedProductGroups);
        Assert.Single(reloaded.BusinessProfile.Addresses);
        Assert.Equal("Caferağa Mah.", reloaded.BusinessProfile.Addresses.First().Neighborhood);
        Assert.Equal("Arka yükleme kapısı", reloaded.BusinessProfile.Addresses.First().FullAddress);
    }

    [Fact]
    public async Task CategoryHierarchy_ParentQuery_AndAutoReleasePayment_WorkOnSqlServer()
    {
        await using var db = CreateDbContext();
        await db.Database.MigrateAsync();

        var suffix = Guid.NewGuid().ToString("N")[..8];
        var parent = new ProductCategory
        {
            Name = $"Parent {suffix}",
            Slug = $"parent-{suffix}",
            IconClass = "bi-box-seam",
            IsActive = true,
            DisplayOrder = 1
        };
        db.ProductCategories.Add(parent);
        await db.SaveChangesAsync();

        var child = new ProductCategory
        {
            ParentCategoryId = parent.Id,
            Name = $"Child {suffix}",
            Slug = $"child-{suffix}",
            IconClass = "bi-box-seam",
            IsActive = true,
            DisplayOrder = 1
        };
        db.ProductCategories.Add(child);
        await db.SaveChangesAsync();

        var user = new ApplicationUser
        {
            Id = $"auto-user-{suffix}",
            UserName = $"auto_{suffix}@batchbuy.test",
            NormalizedUserName = $"AUTO_{suffix}@BATCHBUY.TEST",
            Email = $"auto_{suffix}@batchbuy.test",
            NormalizedEmail = $"AUTO_{suffix}@BATCHBUY.TEST",
            FullName = "Auto User",
            OnboardingStatus = OnboardingStatus.Completed,
            OnboardingCompletedAtUtc = DateTime.UtcNow,
            IsActive = true
        };
        db.Users.Add(user);

        var biz = new BusinessProfile
        {
            UserId = user.Id,
            CompanyName = $"Auto Biz {suffix}",
            BusinessType = "Kafe",
            ContactPersonName = user.FullName,
            BusinessEmail = user.Email,
            BusinessPhone = "05550001122",
            MainAddress = "Test Mah. No:5",
            VerificationStatus = VerificationStatus.Approved,
            VerificationReviewedAtUtc = DateTime.UtcNow
        };
        db.BusinessProfiles.Add(biz);
        await db.SaveChangesAsync();

        var unit = await db.MeasurementUnits.FirstOrDefaultAsync();
        if (unit is null)
        {
            unit = new MeasurementUnit { Name = $"Unit{suffix}", Symbol = $"u{suffix[..4]}", IsActive = true };
            db.MeasurementUnits.Add(unit);
            await db.SaveChangesAsync();
        }

        var product = new Product
        {
            SellerBusinessProfileId = biz.Id,
            CategoryId = child.Id,
            MeasurementUnitId = unit.Id,
            Name = $"Child Product {suffix}",
            Description = "Subcategory test product",
            ReferenceUnitPrice = 200m,
            IsActive = true
        };
        db.Products.Add(product);
        await db.SaveChangesAsync();

        var campaign = new Campaign
        {
            SellerBusinessProfileId = biz.Id,
            ProductId = product.Id,
            MeasurementUnitId = unit.Id,
            Title = $"Child Campaign {suffix}",
            Description = "Parent filter test",
            CampaignUnitPrice = 200m,
            AvailableStock = 100,
            MinPurchaseQuantity = 10,
            BaseDiscount = 5m,
            StartTimeUtc = DateTime.UtcNow.AddHours(-1),
            DurationDays = 4,
            FinalWindowMinutes = 60,
            Status = CampaignStatus.Active
        };
        db.Campaigns.Add(campaign);
        await db.SaveChangesAsync();

        // Filtering by parent category must match campaigns whose product is in a subcategory
        var matched = await db.Campaigns
            .AsNoTracking()
            .Include(c => c.Product).ThenInclude(p => p.Category)
            .AnyAsync(c => c.Id == campaign.Id && (c.Product.CategoryId == parent.Id || c.Product.Category.ParentCategoryId == parent.Id));
        Assert.True(matched);

        // Verify auto-release payment on Completed order without dispute
        var addr = new BusinessAddress
        {
            BusinessProfileId = biz.Id,
            Title = "Merkez",
            City = "İstanbul",
            District = "Kadıköy",
            StreetLine = "Moda Cad.",
            PostalCode = "34710",
            NormalizedKey = CurrencyHelper.NormalizeAddressKey("İstanbul", "Kadıköy", "Moda Cad.", "34710"),
            IsDefault = true,
            IsActive = true
        };
        db.BusinessAddresses.Add(addr);
        await db.SaveChangesAsync();

        var order = new CampaignOrder
        {
            CampaignId = campaign.Id,
            BusinessProfileId = biz.Id,
            DeliveryAddressId = addr.Id,
            DeliveryAddressSnapshot = "Merkez: Moda Cad., Kadıköy/İstanbul (34710)",
            NormalizedDeliveryAddressKey = addr.NormalizedKey,
            Quantity = 10,
            UnitPriceSnapshot = 200m,
            BaseDiscountSnapshot = 5m,
            InitialAmountExpected = 1900m,
            InitialAmountPaid = 1900m,
            Status = OrderStatus.Shipped,
            ShippedAtUtc = DateTime.UtcNow.AddDays(-8)
        };
        db.CampaignOrders.Add(order);
        await db.SaveChangesAsync();

        var payment = new Payment
        {
            CampaignOrderId = order.Id,
            Amount = 1900m,
            Status = PaymentStatus.PaidAndHeld,
            SimulationReference = $"AUTO-{suffix}"
        };
        db.Payments.Add(payment);
        await db.SaveChangesAsync();

        var discountService = new BatchBuy.Services.DiscountService();
        var logger = Microsoft.Extensions.Logging.Abstractions.NullLogger<BatchBuy.Services.CampaignLifecycleService>.Instance;
        var lifecycle = new BatchBuy.Services.CampaignLifecycleService(db, discountService, logger);
        var completedCount = await lifecycle.AutoCompleteShippedOrdersAsync(DateTime.UtcNow);
        Assert.True(completedCount >= 1);

        var refreshedOrder = await db.CampaignOrders.AsNoTracking().Include(o => o.Payments).FirstAsync(o => o.Id == order.Id);
        Assert.Equal(OrderStatus.Completed, refreshedOrder.Status);
        Assert.Equal(PaymentStatus.ReleasedToSeller, refreshedOrder.Payments.Single().Status);
        Assert.Equal(1900m, refreshedOrder.Payments.Single().ReleasedAmount);
    }

    [Fact]
    public async Task OrderLifecycleService_ValidatesOwnershipAndTransitions_OnSqlServer()
    {
        await using var db = CreateDbContext();
        await db.Database.MigrateAsync();

        var suffix = Guid.NewGuid().ToString("N")[..8];
        var sellerUser = new ApplicationUser
        {
            Id = $"lc-seller-{suffix}",
            UserName = $"lcs_{suffix}@batchbuy.test",
            NormalizedUserName = $"LCS_{suffix}@BATCHBUY.TEST",
            Email = $"lcs_{suffix}@batchbuy.test",
            NormalizedEmail = $"LCS_{suffix}@BATCHBUY.TEST",
            FullName = "Lifecycle Seller",
            IsActive = true
        };
        var buyerUser = new ApplicationUser
        {
            Id = $"lc-buyer-{suffix}",
            UserName = $"lcb_{suffix}@batchbuy.test",
            NormalizedUserName = $"LCB_{suffix}@BATCHBUY.TEST",
            Email = $"lcb_{suffix}@batchbuy.test",
            NormalizedEmail = $"LCB_{suffix}@BATCHBUY.TEST",
            FullName = "Lifecycle Buyer",
            IsActive = true
        };
        db.Users.AddRange(sellerUser, buyerUser);

        var sellerBiz = new BusinessProfile
        {
            UserId = sellerUser.Id,
            CompanyName = $"LC Seller Biz {suffix}",
            BusinessType = "Toptancı",
            ContactPersonName = sellerUser.FullName,
            BusinessEmail = sellerUser.Email,
            BusinessPhone = "02120001122",
            MainAddress = "Test Mah.",
            VerificationStatus = VerificationStatus.Approved
        };
        var buyerBiz = new BusinessProfile
        {
            UserId = buyerUser.Id,
            CompanyName = $"LC Buyer Biz {suffix}",
            BusinessType = "Kafe",
            ContactPersonName = buyerUser.FullName,
            BusinessEmail = buyerUser.Email,
            BusinessPhone = "05550001122",
            MainAddress = "Buyer Mah.",
            VerificationStatus = VerificationStatus.Approved
        };
        db.BusinessProfiles.AddRange(sellerBiz, buyerBiz);
        await db.SaveChangesAsync();

        var addr = new BusinessAddress
        {
            BusinessProfileId = buyerBiz.Id,
            Title = "Merkez",
            City = "İstanbul",
            District = "Beşiktaş",
            StreetLine = "Barbaros Blv.",
            PostalCode = "34353",
            NormalizedKey = CurrencyHelper.NormalizeAddressKey("İstanbul", "Beşiktaş", "Barbaros Blv.", "34353"),
            IsDefault = true,
            IsActive = true
        };
        db.BusinessAddresses.Add(addr);

        var cat = await db.ProductCategories.FirstAsync();
        var unit = await db.MeasurementUnits.FirstAsync();
        var product = new Product
        {
            SellerBusinessProfileId = sellerBiz.Id,
            CategoryId = cat.Id,
            MeasurementUnitId = unit.Id,
            Name = $"LC Product {suffix}",
            Description = "Lifecycle test product",
            ReferenceUnitPrice = 100m,
            IsActive = true
        };
        db.Products.Add(product);
        await db.SaveChangesAsync();

        var campaign = new Campaign
        {
            SellerBusinessProfileId = sellerBiz.Id,
            ProductId = product.Id,
            MeasurementUnitId = unit.Id,
            Title = $"LC Campaign {suffix}",
            Description = "Lifecycle test campaign",
            CampaignUnitPrice = 100m,
            AvailableStock = 100,
            MinPurchaseQuantity = 10,
            BaseDiscount = 5m,
            StartTimeUtc = DateTime.UtcNow.AddHours(-1),
            DurationDays = 4,
            Status = CampaignStatus.Active
        };
        db.Campaigns.Add(campaign);
        await db.SaveChangesAsync();

        var order = new CampaignOrder
        {
            CampaignId = campaign.Id,
            BusinessProfileId = buyerBiz.Id,
            DeliveryAddressId = addr.Id,
            DeliveryAddressSnapshot = "Merkez: Barbaros Blv.",
            NormalizedDeliveryAddressKey = addr.NormalizedKey,
            Quantity = 10,
            UnitPriceSnapshot = 100m,
            BaseDiscountSnapshot = 5m,
            InitialAmountExpected = 950m,
            InitialAmountPaid = 950m,
            Status = OrderStatus.Paid,
            PaidAtUtc = DateTime.UtcNow
        };
        db.CampaignOrders.Add(order);
        await db.SaveChangesAsync();

        var lifecycleService = new BatchBuy.Services.OrderLifecycleService(db);

        // Unauthorized seller (buyerBiz pretending to be seller) must fail
        var unauth = await lifecycleService.MarkOrderProcessingAsync(buyerBiz.Id, buyerUser.Id, order.Id);
        Assert.False(unauth.Found);
        Assert.False(unauth.Succeeded);

        // Invalid jump Paid -> Shipped must be rejected
        var invalidJump = await lifecycleService.ShipOrderAsync(sellerBiz.Id, sellerUser.Id, order.Id, null, null, null, null);
        Assert.True(invalidJump.Found);
        Assert.False(invalidJump.Succeeded);

        // Valid Paid -> Processing -> Shipped succeeds and records history
        var proc = await lifecycleService.MarkOrderProcessingAsync(sellerBiz.Id, sellerUser.Id, order.Id);
        Assert.True(proc.Found && proc.Succeeded);

        // Repeated MarkOrderProcessingAsync must be rejected and NOT duplicate history
        var procRepeat = await lifecycleService.MarkOrderProcessingAsync(sellerBiz.Id, sellerUser.Id, order.Id);
        Assert.True(procRepeat.Found && !procRepeat.Succeeded);

        var ship = await lifecycleService.ShipOrderAsync(sellerBiz.Id, sellerUser.Id, order.Id, "İç Teslimat", $"BB-{order.Id:D6}", null, "Yola çıktı");
        Assert.True(ship.Found && ship.Succeeded);

        // Repeated ShipOrderAsync must be rejected and NOT duplicate history
        var shipRepeat = await lifecycleService.ShipOrderAsync(sellerBiz.Id, sellerUser.Id, order.Id, "İç Teslimat", $"BB-{order.Id:D6}", null, "Tekrar");
        Assert.True(shipRepeat.Found && !shipRepeat.Succeeded);

        var history = await db.OrderStatusHistories.AsNoTracking()
            .Where(h => h.CampaignOrderId == order.Id)
            .OrderBy(h => h.CreatedAtUtc)
            .ToListAsync();
        Assert.Equal(2, history.Count);
        Assert.Equal(OrderStatus.Processing, history[0].NewStatus);
        Assert.Equal(OrderStatus.Shipped, history[1].NewStatus);
    }

    [Fact]
    public async Task HistoricalInvoice_PreservesOriginalDiscount_AndExpiredOrderLeavesCampaignActive()
    {
        await using var db = CreateDbContext();
        await db.Database.MigrateAsync();

        var suffix = Guid.NewGuid().ToString("N")[..8];
        var user = new ApplicationUser
        {
            Id = $"inv-user-{suffix}",
            UserName = $"inv_{suffix}@batchbuy.test",
            NormalizedUserName = $"INV_{suffix}@BATCHBUY.TEST",
            Email = $"inv_{suffix}@batchbuy.test",
            NormalizedEmail = $"INV_{suffix}@BATCHBUY.TEST",
            FullName = "Invoice Test User",
            IsActive = true
        };
        db.Users.Add(user);

        var biz = new BusinessProfile
        {
            UserId = user.Id,
            CompanyName = $"Inv Biz {suffix}",
            BusinessType = "Kafe",
            ContactPersonName = user.FullName,
            BusinessEmail = user.Email,
            BusinessPhone = "05559998877",
            MainAddress = "Test Mah.",
            VerificationStatus = VerificationStatus.Approved
        };
        db.BusinessProfiles.Add(biz);
        await db.SaveChangesAsync();

        var addr = new BusinessAddress
        {
            BusinessProfileId = biz.Id,
            Title = "Depo",
            City = "İstanbul",
            District = "Şişli",
            StreetLine = "Halaskargazi Cad.",
            PostalCode = "34360",
            NormalizedKey = CurrencyHelper.NormalizeAddressKey("İstanbul", "Şişli", "Halaskargazi Cad.", "34360"),
            IsDefault = true,
            IsActive = true
        };
        db.BusinessAddresses.Add(addr);

        var cat = await db.ProductCategories.FirstAsync();
        var unit = await db.MeasurementUnits.FirstAsync();
        var product = new Product
        {
            SellerBusinessProfileId = biz.Id,
            CategoryId = cat.Id,
            MeasurementUnitId = unit.Id,
            Name = $"Inv Product {suffix}",
            Description = "Invoice snapshot test",
            ReferenceUnitPrice = 100m,
            IsActive = true
        };
        db.Products.Add(product);
        await db.SaveChangesAsync();

        var campaign = new Campaign
        {
            SellerBusinessProfileId = biz.Id,
            ProductId = product.Id,
            MeasurementUnitId = unit.Id,
            Title = $"Inv Campaign {suffix}",
            Description = "Snapshot test",
            CampaignUnitPrice = 100m,
            AvailableStock = 200,
            MinPurchaseQuantity = 10,
            BaseDiscount = 5m,
            StartTimeUtc = DateTime.UtcNow.AddHours(-2),
            DurationDays = 5,
            Status = CampaignStatus.Active,
            DiscountTiers = new List<CampaignDiscountTier>
            {
                new() { RequiredVolume = 50, DiscountPercentage = 15m }
            }
        };
        db.Campaigns.Add(campaign);
        await db.SaveChangesAsync();

        var order1 = new CampaignOrder
        {
            CampaignId = campaign.Id,
            BusinessProfileId = biz.Id,
            DeliveryAddressId = addr.Id,
            DeliveryAddressSnapshot = "Depo",
            NormalizedDeliveryAddressKey = addr.NormalizedKey,
            Quantity = 10,
            UnitPriceSnapshot = 100m,
            BaseDiscountSnapshot = 5m,
            InitialAmountExpected = 950m,
            InitialAmountPaid = 950m,
            Status = OrderStatus.Paid,
            PaidAtUtc = DateTime.UtcNow
        };
        var expiredOrder = new CampaignOrder
        {
            CampaignId = campaign.Id,
            BusinessProfileId = biz.Id,
            DeliveryAddressId = addr.Id,
            DeliveryAddressSnapshot = "Depo",
            NormalizedDeliveryAddressKey = addr.NormalizedKey,
            Quantity = 20,
            UnitPriceSnapshot = 100m,
            BaseDiscountSnapshot = 5m,
            InitialAmountExpected = 1900m,
            Status = OrderStatus.AwaitingPayment,
            CreatedAtUtc = DateTime.UtcNow.AddHours(-49)
        };
        db.CampaignOrders.AddRange(order1, expiredOrder);
        await db.SaveChangesAsync();

        var invoice = new Invoice
        {
            InvoiceNumber = $"INV-TEST-{suffix}",
            CampaignOrderId = order1.Id,
            BuyerCompanyName = biz.CompanyName,
            SellerCompanyName = biz.CompanyName,
            CampaignTitle = campaign.Title,
            ProductName = product.Name,
            UnitSymbol = unit.Symbol,
            Quantity = 10,
            OriginalUnitPrice = 100m,
            AppliedDiscountPercentage = 5m,
            FinalUnitPrice = 95m,
            Subtotal = 1000m,
            TotalAmount = 950m,
            PaymentStatusSnapshot = "Ödendi",
            OrderStatusSnapshot = "Sipariş Alındı"
        };
        db.Invoices.Add(invoice);
        await db.SaveChangesAsync();

        // Run lifecycle: expiredOrder expires, campaign MUST remain Active
        var discountService = new BatchBuy.Services.DiscountService();
        var logger = Microsoft.Extensions.Logging.Abstractions.NullLogger<BatchBuy.Services.CampaignLifecycleService>.Instance;
        var lifecycle = new BatchBuy.Services.CampaignLifecycleService(db, discountService, logger);
        await lifecycle.ProcessCampaignAsync(campaign.Id);

        var reloadedCampaign = await db.Campaigns.AsNoTracking().FirstAsync(c => c.Id == campaign.Id);
        var reloadedExpired = await db.CampaignOrders.AsNoTracking().FirstAsync(o => o.Id == expiredOrder.Id);
        var reloadedInvoice = await db.Invoices.AsNoTracking().FirstAsync(i => i.Id == invoice.Id);

        Assert.Equal(CampaignStatus.Active, reloadedCampaign.Status);
        Assert.Equal(OrderStatus.Expired, reloadedExpired.Status);
        Assert.Equal(5m, reloadedInvoice.AppliedDiscountPercentage);
        Assert.Equal(950m, reloadedInvoice.TotalAmount);
    }
}
