using BatchBuy.Enums;
using BatchBuy.Helpers;
using BatchBuy.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace BatchBuy.Data;

public static class DbInitializer
{
    // Shared development-only password (UNSAFE for production!)
    public const string DevPassword = "BatchBuy!Dev123";

    public static async Task SeedAsync(IServiceProvider serviceProvider)
    {
        var db = serviceProvider.GetRequiredService<ApplicationDbContext>();
        var roleManager = serviceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = serviceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        // 1. Roles
        string[] roles = { "Admin", "Buyer", "Seller" };
        foreach (var role in roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole(role));
            }
        }

        // 2. Categories
        var categorySeed = new[]
        {
            new { Name = "Kahve ve Çay", Slug = "kahve-ve-cay", Icon = "bi-cup-hot", Order = 1, Desc = "Kafe ve restoranlar için çekirdek kahve, filtre kahve ve çay çeşitleri." },
            new { Name = "Fırıncılık Ürünleri", Slug = "firincilik-urunleri", Icon = "bi-shop", Order = 2, Desc = "Un, maya, şeker ve pastacılık hammaddeleri." },
            new { Name = "Gıda ve Kuru Malzemeler", Slug = "gida-ve-kuru-malzemeler", Icon = "bi-basket2", Order = 3, Desc = "Bakliyat, pirinç, makarna ve toplu tüketim gıda ürünleri." },
            new { Name = "Ambalaj Ürünleri", Slug = "ambalaj-urunleri", Icon = "bi-box-seam", Order = 4, Desc = "Karton bardak, paket servis kutuları ve hijyenik ambalajlar." },
            new { Name = "Süt ve Süt Ürünleri", Slug = "sut-ve-sut-urunleri", Icon = "bi-droplet", Order = 5, Desc = "Barista sütü, krema ve peynir çeşitleri." },
            new { Name = "İçecekler", Slug = "icecekler", Icon = "bi-cup-straw", Order = 6, Desc = "Meyve suları, maden suları ve soğuk içecekler." }
        };

        foreach (var c in categorySeed)
        {
            if (!await db.ProductCategories.AnyAsync(x => x.Slug == c.Slug))
            {
                db.ProductCategories.Add(new ProductCategory
                {
                    Name = c.Name,
                    Slug = c.Slug,
                    IconClass = c.Icon,
                    DisplayOrder = c.Order,
                    Description = c.Desc,
                    IsActive = true
                });
            }
        }
        await db.SaveChangesAsync();

        // 3. Measurement units
        var unitSeed = new[]
        {
            new { Name = "Kilogram", Symbol = "kg" },
            new { Name = "Litre", Symbol = "litre" },
            new { Name = "Adet", Symbol = "adet" },
            new { Name = "Paket", Symbol = "paket" },
            new { Name = "Koli", Symbol = "koli" },
            new { Name = "Çuval", Symbol = "çuval" }
        };

        foreach (var u in unitSeed)
        {
            if (!await db.MeasurementUnits.AnyAsync(x => x.Symbol == u.Symbol))
            {
                db.MeasurementUnits.Add(new MeasurementUnit
                {
                    Name = u.Name,
                    Symbol = u.Symbol,
                    IsActive = true
                });
            }
        }
        await db.SaveChangesAsync();

        // 4. Development Users & Business Profiles
        var adminUser = await EnsureUserAsync(userManager, "admin@batchbuy.test", "BatchBuy Yönetici", "Admin");
        var buyer1User = await EnsureUserAsync(userManager, "buyer1@batchbuy.test", "Ayşe Demir", "Buyer");
        var buyer2User = await EnsureUserAsync(userManager, "buyer2@batchbuy.test", "Mehmet Kaya", "Buyer");
        var sellerUser = await EnsureUserAsync(userManager, "seller@batchbuy.test", "Selin Yıldız", "Buyer", "Seller");
        var pendingSellerUser = await EnsureUserAsync(userManager, "pendingseller@batchbuy.test", "Kerem Arslan", "Buyer");

        var buyer1Biz = await EnsureBusinessAsync(db, buyer1User, "Roast & Sip Kafe Ltd.", "Kafe / Kahve Evi", "Ayşe Demir", "02125550101", "Moda Cad. No:42, Kadıköy/İstanbul", "1234567890", VerificationStatus.Approved, "İstanbul", "Kadıköy", "Moda Cad. No:42", "34710");
        var buyer2Biz = await EnsureBusinessAsync(db, buyer2User, "Fırın Atölyesi Gıda A.Ş.", "Fırın / Pastane", "Mehmet Kaya", "02165550202", "Bağdat Cad. No:118, Kadıköy/İstanbul", "2345678901", VerificationStatus.Approved, "İstanbul", "Kadıköy", "Bağdat Cad. No:118", "34728");
        var sellerBiz = await EnsureBusinessAsync(db, sellerUser, "Anadolu Tedarik Gıda San. Tic.", "Toptancı / Üretici", "Selin Yıldız", "02125550303", "İkitelli OSB Blok 4, Başakşehir/İstanbul", "3456789012", VerificationStatus.Approved, "İstanbul", "Başakşehir", "İkitelli OSB Blok 4", "34490");
        var pendingBiz = await EnsureBusinessAsync(db, pendingSellerUser, "Ege Ambalaj Çözümleri", "KOBİ / Ambalaj", "Kerem Arslan", "02325550404", "Atatürk OSB Sok. 12, Çiğli/İzmir", "4567890123", VerificationStatus.Pending, "İzmir", "Çiğli", "Atatürk OSB Sok. 12", "35620");

        if (!await db.SellerApplications.AnyAsync(a => a.BusinessProfileId == sellerBiz.Id))
        {
            db.SellerApplications.Add(new SellerApplication
            {
                BusinessProfileId = sellerBiz.Id,
                ApplicationNote = "Türkiye geneli gıda ve kahve toptan tedarikçisiyiz.",
                Status = SellerApplicationStatus.Approved,
                ReviewNote = "Akademik simülasyon kapsamında onaylandı.",
                ReviewedByUserId = adminUser.Id,
                ReviewedAtUtc = DateTime.UtcNow.AddDays(-10)
            });
        }

        if (!await db.SellerApplications.AnyAsync(a => a.BusinessProfileId == pendingBiz.Id))
        {
            db.SellerApplications.Add(new SellerApplication
            {
                BusinessProfileId = pendingBiz.Id,
                ApplicationNote = "Karton bardak ve paket servis ambalajı satıcısı olmak istiyoruz.",
                Status = SellerApplicationStatus.Pending
            });
        }
        await db.SaveChangesAsync();

        // 5. Idempotently ensure 12 distinct demo products (2 per category) with ProductImage records
        var catCoffee = await db.ProductCategories.FirstAsync(c => c.Slug == "kahve-ve-cay");
        var catBakery = await db.ProductCategories.FirstAsync(c => c.Slug == "firincilik-urunleri");
        var catFood = await db.ProductCategories.FirstAsync(c => c.Slug == "gida-ve-kuru-malzemeler");
        var catPack = await db.ProductCategories.FirstAsync(c => c.Slug == "ambalaj-urunleri");
        var catMilk = await db.ProductCategories.FirstAsync(c => c.Slug == "sut-ve-sut-urunleri");
        var catDrink = await db.ProductCategories.FirstAsync(c => c.Slug == "icecekler");

        var unitKg = await db.MeasurementUnits.FirstAsync(u => u.Symbol == "kg");
        var unitKoli = await db.MeasurementUnits.FirstAsync(u => u.Symbol == "koli");
        var unitCuval = await db.MeasurementUnits.FirstAsync(u => u.Symbol == "çuval");
        var unitPaket = await db.MeasurementUnits.FirstAsync(u => u.Symbol == "paket");

        var pCoffee = await EnsureProductWithImageAsync(db, sellerBiz.Id, catCoffee.Id, unitKg.Id, "AR-ESP-001",
            "Brezilya Arabica Espresso Çekirdek Kahve (Orta Kavrum)", "Anadolu Roast", 620.00m,
            "Kafeler ve zincir işletmeler için dengeli gövdeli, çikolata ve fındık notalı taze kavrulmuş %100 Arabica çekirdek kahve.",
            "coffee-beans.jpg");

        var pTea = await EnsureProductWithImageAsync(db, sellerBiz.Id, catCoffee.Id, unitKg.Id, "AR-CAY-002",
            "Karadeniz Dökme Siyah Çay (5 kg Kraft Paket)", "Anadolu Dem", 340.00m,
            "Kafe, restoran ve ofisler için parlak demli, yoğun aromalı toplu tüketim siyah çay.",
            "black-tea.jpg");

        var pFlour = await EnsureProductWithImageAsync(db, sellerBiz.Id, catBakery.Id, unitCuval.Id, "AB-UN-025",
            "Tip 550 Profesyonel Pastacılık Unu (25 kg Çuval)", "AltınBaşak", 690.00m,
            "Kruvasan, brioche ve artisan ekmek üretimi için yüksek proteinli profesyonel buğday unu.",
            "pastry-flour.jpg");

        var pSugar = await EnsureProductWithImageAsync(db, sellerBiz.Id, catBakery.Id, unitCuval.Id, "AB-SKR-025",
            "Kristal Toz Şeker (25 kg Toptan Çuval)", "Anadolu Şeker", 980.00m,
            "Pastane, kafe ve imalathaneler için yüksek saflıkta ince kristal beyaz toz şeker.",
            "granulated-sugar.jpg");

        var pRice = await EnsureProductWithImageAsync(db, sellerBiz.Id, catFood.Id, unitCuval.Id, "GD-PRN-010",
            "Gönen Baldo Pirinç (10 kg Toplu Paket)", "Bereket Gıda", 640.00m,
            "Restoran ve yemekhaneler için tane tane pişen birinci kalite yerli baldo pirinç.",
            "baldo-rice.jpg");

        var pPasta = await EnsureProductWithImageAsync(db, sellerBiz.Id, catFood.Id, unitKoli.Id, "GD-MKR-020",
            "Durum Buğdayı Penne Makarna (20 x 500 g Koli)", "Bereket Gıda", 420.00m,
            "Profesyonel mutfaklar için formunu koruyan %100 durum buğdayından üretilmiş penne makarna.",
            "bulk-pasta.jpg");

        var pCup = await EnsureProductWithImageAsync(db, sellerBiz.Id, catPack.Id, unitKoli.Id, "EP-KRT-008",
            "Çift Duvarlı 8 oz Karton Bardak (1000'li Koli)", "EkoPaket", 1450.00m,
            "Sıcak içecek servisi için ısı yalıtımlı, baskısız kraft çift duvarlı karton bardak. Koli içi 1000 adet.",
            "kraft-cups.jpg");

        var pBox = await EnsureProductWithImageAsync(db, sellerBiz.Id, catPack.Id, unitPaket.Id, "EP-KTU-100",
            "Kraft Paket Servis Kutusu (100'lü Paket)", "EkoPaket", 520.00m,
            "Sıcak ve soğuk yemek paket servisi için sızdırmaz, geri dönüştürülebilir kraft karton kutu.",
            "takeaway-boxes.jpg");

        var pMilk = await EnsureProductWithImageAsync(db, sellerBiz.Id, catMilk.Id, unitKoli.Id, "SE-BRT-012",
            "Barista Sütü %3,5 Yağlı (12 x 1 Litre Koli)", "SütEvi", 540.00m,
            "Latte art için ideal köpük performansı sağlayan tam yağlı profesyonel barista sütü.",
            "barista-milk.jpg");

        var pCheese = await EnsureProductWithImageAsync(db, sellerBiz.Id, catMilk.Id, unitKoli.Id, "SE-PYN-005",
            "Tam Yağlı Klasik Beyaz Peynir (5 kg Teneke)", "SütEvi", 1280.00m,
            "Kahvaltı servisi ve mutfak kullanımı için olgunlaştırılmış klasik inek beyaz peyniri.",
            "white-cheese.jpg");

        var pJuice = await EnsureProductWithImageAsync(db, sellerBiz.Id, catDrink.Id, unitKoli.Id, "IC-PRT-012",
            "%100 Doğal Portakal Suyu (12 x 1 Litre Cam Şişe)", "Bahçe İçecek", 760.00m,
            "Katkısız ve ilave şekersiz taze sıkım lezzetinde cam şişe portakal suyu kolisi.",
            "orange-juice.svg");

        var pSoda = await EnsureProductWithImageAsync(db, sellerBiz.Id, catDrink.Id, unitKoli.Id, "IC-MDN-024",
            "Doğal Mineralli Maden Suyu (24 x 200 ml Koli)", "Kaynak Su", 240.00m,
            "Kafe, restoran ve ofis tüketimi için yeşil cam şişede zengin mineralli soda kolisi.",
            "sparkling-water.svg");

        var now = DateTime.UtcNow;

        // 6. Seed Campaigns covering Active, Closing Soon, Scheduled, Settled
        if (!await db.Campaigns.AnyAsync())
        {
            var activeCoffee = new Campaign
            {
                SellerBusinessProfileId = sellerBiz.Id,
                ProductId = pCoffee.Id,
                MeasurementUnitId = unitKg.Id,
                Title = "Toplu Alım: Brezilya Arabica Çekirdek Kahve",
                Description = "KDV ve tedarikçi teslimatı dahil haftalık kavrum espresso çekirdeği kampanyası. Toplam hacim arttıkça tüm katılımcılar aynı nihai indirimden yararlanır.",
                CampaignUnitPrice = 600.00m,
                AvailableStock = 1000,
                TotalPaidQuantity = 60,
                MinPurchaseQuantity = 10,
                BaseDiscount = 5.00m,
                MaxBuyers = 25,
                BuyerCapMode = BuyerCapMode.ByBusinessId,
                StartTimeUtc = now.AddHours(-6),
                DurationDays = 5,
                FinalWindowMinutes = 60,
                Status = CampaignStatus.Active,
                IsFeatured = true,
                PublishedAtUtc = now.AddHours(-7),
                DiscountTiers = new List<CampaignDiscountTier>
                {
                    new() { RequiredVolume = 50, DiscountPercentage = 10.00m },
                    new() { RequiredVolume = 150, DiscountPercentage = 15.00m },
                    new() { RequiredVolume = 300, DiscountPercentage = 22.00m }
                }
            };

            var activeCup = new Campaign
            {
                SellerBusinessProfileId = sellerBiz.Id,
                ProductId = pCup.Id,
                MeasurementUnitId = unitKoli.Id,
                Title = "Çift Duvarlı 8 oz Karton Bardak – Koli Kampanyası",
                Description = "Son 36 saat! Paket servis ve take-away işletmeleri için avantajlı karton bardak toplu alımı.",
                CampaignUnitPrice = 1400.00m,
                AvailableStock = 200,
                TotalPaidQuantity = 30,
                MinPurchaseQuantity = 5,
                BaseDiscount = 6.00m,
                StartTimeUtc = now.AddHours(-84),
                DurationDays = 5,
                FinalWindowMinutes = 60,
                Status = CampaignStatus.Active,
                IsFeatured = true,
                PublishedAtUtc = now.AddHours(-85),
                DiscountTiers = new List<CampaignDiscountTier>
                {
                    new() { RequiredVolume = 25, DiscountPercentage = 12.00m },
                    new() { RequiredVolume = 60, DiscountPercentage = 18.00m },
                    new() { RequiredVolume = 100, DiscountPercentage = 24.00m }
                }
            };

            var scheduledFlour = new Campaign
            {
                SellerBusinessProfileId = sellerBiz.Id,
                ProductId = pFlour.Id,
                MeasurementUnitId = unitCuval.Id,
                Title = "Yakında: Profesyonel Pastacılık Unu (25 kg)",
                Description = "Fırın ve pastaneler için planlanmış haftalık toplu un alımı.",
                CampaignUnitPrice = 680.00m,
                AvailableStock = 400,
                TotalPaidQuantity = 0,
                MinPurchaseQuantity = 10,
                BaseDiscount = 4.00m,
                StartTimeUtc = now.AddDays(2),
                DurationDays = 4,
                FinalWindowMinutes = 30,
                Status = CampaignStatus.Scheduled,
                IsFeatured = false,
                PublishedAtUtc = now.AddHours(-2),
                DiscountTiers = new List<CampaignDiscountTier>
                {
                    new() { RequiredVolume = 50, DiscountPercentage = 9.00m },
                    new() { RequiredVolume = 120, DiscountPercentage = 14.00m }
                }
            };

            var settledMilk = new Campaign
            {
                SellerBusinessProfileId = sellerBiz.Id,
                ProductId = pMilk.Id,
                MeasurementUnitId = unitKoli.Id,
                Title = "Tamamlanan Kampanya: Barista Sütü 12'li Koli",
                Description = "Başarıyla sonuçlanmış örnek kampanya. Satıcı gönderim ve cashback akışlarını incelemek için kullanılabilir.",
                CampaignUnitPrice = 520.00m,
                AvailableStock = 300,
                TotalPaidQuantity = 100,
                MinPurchaseQuantity = 10,
                BaseDiscount = 5.00m,
                StartTimeUtc = now.AddDays(-6),
                DurationDays = 4,
                FinalWindowMinutes = 60,
                Status = CampaignStatus.Settled,
                IsFeatured = true,
                PublishedAtUtc = now.AddDays(-7),
                ClosedAtUtc = now.AddDays(-2),
                SettledAtUtc = now.AddDays(-2),
                FinalDiscountPercentage = 15.00m,
                DiscountTiers = new List<CampaignDiscountTier>
                {
                    new() { RequiredVolume = 40, DiscountPercentage = 10.00m },
                    new() { RequiredVolume = 100, DiscountPercentage = 15.00m }
                }
            };

            db.Campaigns.AddRange(activeCoffee, activeCup, scheduledFlour, settledMilk);
            await db.SaveChangesAsync();

            var buyer1Addr = await db.BusinessAddresses.FirstAsync(a => a.BusinessProfileId == buyer1Biz.Id);
            var buyer2Addr = await db.BusinessAddresses.FirstAsync(a => a.BusinessProfileId == buyer2Biz.Id);

            var orderCoffee1 = new CampaignOrder
            {
                CampaignId = activeCoffee.Id,
                BusinessProfileId = buyer1Biz.Id,
                DeliveryAddressId = buyer1Addr.Id,
                DeliveryAddressSnapshot = $"{buyer1Addr.Title} — {buyer1Addr.StreetLine}, {buyer1Addr.District}/{buyer1Addr.City} ({buyer1Addr.PostalCode})",
                NormalizedDeliveryAddressKey = buyer1Addr.NormalizedKey,
                Quantity = 40,
                UnitPriceSnapshot = 600.00m,
                BaseDiscountSnapshot = 5.00m,
                InitialAmountExpected = CurrencyHelper.CalculateAmount(40, 600.00m, 5.00m),
                InitialAmountPaid = CurrencyHelper.CalculateAmount(40, 600.00m, 5.00m),
                Status = OrderStatus.Paid,
                PaidAtUtc = now.AddHours(-4)
            };

            var orderCoffee2 = new CampaignOrder
            {
                CampaignId = activeCoffee.Id,
                BusinessProfileId = buyer2Biz.Id,
                DeliveryAddressId = buyer2Addr.Id,
                DeliveryAddressSnapshot = $"{buyer2Addr.Title} — {buyer2Addr.StreetLine}, {buyer2Addr.District}/{buyer2Addr.City} ({buyer2Addr.PostalCode})",
                NormalizedDeliveryAddressKey = buyer2Addr.NormalizedKey,
                Quantity = 20,
                UnitPriceSnapshot = 600.00m,
                BaseDiscountSnapshot = 5.00m,
                InitialAmountExpected = CurrencyHelper.CalculateAmount(20, 600.00m, 5.00m),
                InitialAmountPaid = CurrencyHelper.CalculateAmount(20, 600.00m, 5.00m),
                Status = OrderStatus.Paid,
                PaidAtUtc = now.AddHours(-2)
            };

            var initMilk1 = CurrencyHelper.CalculateAmount(60, 520.00m, 5.00m);
            var finalMilk1 = CurrencyHelper.CalculateAmount(60, 520.00m, 15.00m);
            var orderMilk1 = new CampaignOrder
            {
                CampaignId = settledMilk.Id,
                BusinessProfileId = buyer1Biz.Id,
                DeliveryAddressId = buyer1Addr.Id,
                DeliveryAddressSnapshot = $"{buyer1Addr.Title} — {buyer1Addr.StreetLine}, {buyer1Addr.District}/{buyer1Addr.City} ({buyer1Addr.PostalCode})",
                NormalizedDeliveryAddressKey = buyer1Addr.NormalizedKey,
                Quantity = 60,
                UnitPriceSnapshot = 520.00m,
                BaseDiscountSnapshot = 5.00m,
                InitialAmountExpected = initMilk1,
                InitialAmountPaid = initMilk1,
                FinalDiscountPercentage = 15.00m,
                AmountAtFinalDiscount = finalMilk1,
                Status = OrderStatus.Paid,
                PaidAtUtc = now.AddDays(-5)
            };

            var initMilk2 = CurrencyHelper.CalculateAmount(40, 520.00m, 5.00m);
            var finalMilk2 = CurrencyHelper.CalculateAmount(40, 520.00m, 15.00m);
            var orderMilk2 = new CampaignOrder
            {
                CampaignId = settledMilk.Id,
                BusinessProfileId = buyer2Biz.Id,
                DeliveryAddressId = buyer2Addr.Id,
                DeliveryAddressSnapshot = $"{buyer2Addr.Title} — {buyer2Addr.StreetLine}, {buyer2Addr.District}/{buyer2Addr.City} ({buyer2Addr.PostalCode})",
                NormalizedDeliveryAddressKey = buyer2Addr.NormalizedKey,
                Quantity = 40,
                UnitPriceSnapshot = 520.00m,
                BaseDiscountSnapshot = 5.00m,
                InitialAmountExpected = initMilk2,
                InitialAmountPaid = initMilk2,
                FinalDiscountPercentage = 15.00m,
                AmountAtFinalDiscount = finalMilk2,
                Status = OrderStatus.Shipped,
                PaidAtUtc = now.AddDays(-5),
                ProcessingAtUtc = now.AddDays(-2),
                ShippedAtUtc = now.AddDays(-1)
            };

            db.CampaignOrders.AddRange(orderCoffee1, orderCoffee2, orderMilk1, orderMilk2);
            await db.SaveChangesAsync();

            db.Payments.AddRange(
                new Payment { CampaignOrderId = orderCoffee1.Id, Amount = orderCoffee1.InitialAmountPaid, Status = PaymentStatus.PaidAndHeld, SimulationReference = "SEED-OK-001", PaidAtUtc = now.AddHours(-4) },
                new Payment { CampaignOrderId = orderCoffee2.Id, Amount = orderCoffee2.InitialAmountPaid, Status = PaymentStatus.PaidAndHeld, SimulationReference = "SEED-OK-002", PaidAtUtc = now.AddHours(-2) },
                new Payment { CampaignOrderId = orderMilk1.Id, Amount = initMilk1, Status = PaymentStatus.PaidAndHeld, SimulationReference = "SEED-OK-003", PaidAtUtc = now.AddDays(-5) },
                new Payment { CampaignOrderId = orderMilk2.Id, Amount = initMilk2, Status = PaymentStatus.PaidAndHeld, SimulationReference = "SEED-OK-004", PaidAtUtc = now.AddDays(-5) }
            );

            db.CashbackTransactions.AddRange(
                new CashbackTransaction
                {
                    CampaignOrderId = orderMilk1.Id,
                    Amount = initMilk1 - finalMilk1,
                    AppliedFinalDiscount = 15.00m,
                    Status = CashbackStatus.Pending,
                    Note = "Kampanya %15 indirimle sonuçlandı. Teslimat onayı sonrası tamamlanacak."
                },
                new CashbackTransaction
                {
                    CampaignOrderId = orderMilk2.Id,
                    Amount = initMilk2 - finalMilk2,
                    AppliedFinalDiscount = 15.00m,
                    Status = CashbackStatus.Pending,
                    Note = "Kampanya %15 indirimle sonuçlandı. Teslimat onayı sonrası tamamlanacak."
                }
            );

            db.Shipments.Add(new Shipment
            {
                CampaignOrderId = orderMilk2.Id,
                CarrierName = "Yurtiçi Kargo",
                TrackingNumber = "BB-TR-2026-88412",
                ShippedAtUtc = now.AddDays(-1),
                Notes = "Soğuk zincir koruyucu koli ile sevk edildi."
            });

            db.Notifications.AddRange(
                new Notification
                {
                    UserId = buyer1User.Id,
                    Type = NotificationType.CashbackIssued,
                    Title = "Cashback Tanımlandı",
                    Message = $"Barista Sütü kampanyası %15 indirimle sonuçlandı. {CurrencyHelper.FormatTry(initMilk1 - finalMilk1)} cashback beklemede.",
                    TargetUrl = "/Buyer",
                    IsRead = false
                },
                new Notification
                {
                    UserId = sellerUser.Id,
                    Type = NotificationType.CampaignSettled,
                    Title = "Kampanyanız Sonuçlandı",
                    Message = "Barista Sütü kampanyası tamamlandı. Siparişleri Satıcı Paneli üzerinden hazırlayabilirsiniz.",
                    TargetUrl = "/Seller/Orders",
                    IsRead = false
                },
                new Notification
                {
                    UserId = adminUser.Id,
                    Type = NotificationType.AdminAlert,
                    Title = "Bekleyen Satıcı Başvurusu",
                    Message = "Ege Ambalaj Çözümleri işletmesinin satıcı ve doğrulama başvurusu incelemenizi bekliyor.",
                    TargetUrl = "/Admin",
                    IsRead = false
                }
            );

            await db.SaveChangesAsync();
        }

        // 7. Ensure additional active demo campaigns exist so every category looks populated
        await EnsureExtraCampaignAsync(db, sellerBiz.Id, pRice.Id, unitCuval.Id,
            "Gönen Baldo Pirinç – 10 kg Toplu Paket", 620.00m, 300, 10, 5.00m, now.AddHours(-10), 5, true,
            new[] { (40, 10.00m), (100, 16.00m) });
        await EnsureExtraCampaignAsync(db, sellerBiz.Id, pBox.Id, unitPaket.Id,
            "Kraft Paket Servis Kutusu – 100'lü Paket", 500.00m, 400, 10, 7.00m, now.AddHours(-8), 4, true,
            new[] { (50, 12.00m), (120, 18.00m) });
        await EnsureExtraCampaignAsync(db, sellerBiz.Id, pJuice.Id, unitKoli.Id,
            "%100 Doğal Portakal Suyu – 12'li Cam Şişe", 740.00m, 250, 5, 5.00m, now.AddHours(-18), 4, true,
            new[] { (30, 11.00m), (80, 17.00m) });
        await EnsureExtraCampaignAsync(db, sellerBiz.Id, pTea.Id, unitKg.Id,
            "Karadeniz Dökme Siyah Çay – 5 kg Paket", 330.00m, 500, 10, 6.00m, now.AddHours(-80), 5, false,
            new[] { (60, 12.00m), (150, 19.00m) });
        await EnsureExtraCampaignAsync(db, sellerBiz.Id, pCheese.Id, unitKoli.Id,
            "Klasik Beyaz Peynir – 5 kg Teneke", 1240.00m, 180, 5, 4.00m, now.AddHours(-76), 5, false,
            new[] { (25, 9.00m), (60, 15.00m) });
        await EnsureExtraCampaignAsync(db, sellerBiz.Id, pSoda.Id, unitKoli.Id,
            "Doğal Maden Suyu – 24'lü Cam Şişe Koli", 230.00m, 600, 10, 5.00m, now.AddHours(-12), 6, false,
            new[] { (80, 10.00m), (200, 18.00m) });
    }

    private static async Task<Product> EnsureProductWithImageAsync(
        ApplicationDbContext db,
        int sellerBizId,
        int categoryId,
        int unitId,
        string sku,
        string name,
        string brand,
        decimal refPrice,
        string description,
        string demoImageFileName)
    {
        var product = await db.Products.Include(p => p.Images).FirstOrDefaultAsync(p => p.Sku == sku);
        if (product is null)
        {
            product = new Product
            {
                SellerBusinessProfileId = sellerBizId,
                CategoryId = categoryId,
                MeasurementUnitId = unitId,
                Name = name,
                Brand = brand,
                Sku = sku,
                Description = description,
                ReferenceUnitPrice = refPrice,
                IsActive = true
            };
            db.Products.Add(product);
            await db.SaveChangesAsync();
        }

        var storedKey = $"{ImageHelper.DemoPrefix}{demoImageFileName}";
        if (!product.Images.Any(i => i.StoredFileName == storedKey))
        {
            db.ProductImages.Add(new ProductImage
            {
                ProductId = product.Id,
                StoredFileName = storedKey,
                OriginalFileName = demoImageFileName,
                ContentType = "image/png",
                FileSizeBytes = 0,
                SortOrder = 0,
                IsPrimary = !product.Images.Any(i => i.IsPrimary && i.IsActive),
                IsActive = true
            });
            await db.SaveChangesAsync();
        }

        return product;
    }

    private static async Task EnsureExtraCampaignAsync(
        ApplicationDbContext db,
        int sellerBizId,
        int productId,
        int unitId,
        string title,
        decimal unitPrice,
        int stock,
        int minQty,
        decimal baseDiscount,
        DateTime startUtc,
        int durationDays,
        bool isFeatured,
        (int Volume, decimal Discount)[] tiers)
    {
        if (await db.Campaigns.AnyAsync(c => c.Title == title))
            return;

        db.Campaigns.Add(new Campaign
        {
            SellerBusinessProfileId = sellerBizId,
            ProductId = productId,
            MeasurementUnitId = unitId,
            Title = title,
            Description = "KDV ve tedarikçi teslimatı dahil toplu alım kampanyası. Tüm ödenmiş alıcılar kampanya sonunda aynı nihai indirimden yararlanır.",
            CampaignUnitPrice = unitPrice,
            AvailableStock = stock,
            TotalPaidQuantity = 0,
            MinPurchaseQuantity = minQty,
            BaseDiscount = baseDiscount,
            StartTimeUtc = startUtc,
            DurationDays = durationDays,
            FinalWindowMinutes = 60,
            Status = CampaignStatus.Active,
            IsFeatured = isFeatured,
            PublishedAtUtc = startUtc.AddHours(-1),
            DiscountTiers = tiers.Select(t => new CampaignDiscountTier
            {
                RequiredVolume = t.Volume,
                DiscountPercentage = t.Discount
            }).ToList()
        });
        await db.SaveChangesAsync();
    }

    private static async Task<ApplicationUser> EnsureUserAsync(UserManager<ApplicationUser> userManager, string email, string fullName, params string[] roles)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user is null)
        {
            user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                FullName = fullName,
                EmailConfirmed = true,
                IsActive = true
            };
            var result = await userManager.CreateAsync(user, DevPassword);
            if (!result.Succeeded)
            {
                throw new InvalidOperationException($"Seed user '{email}' oluşturulamadı: {string.Join(", ", result.Errors.Select(e => e.Description))}");
            }
        }

        foreach (var role in roles)
        {
            if (!await userManager.IsInRoleAsync(user, role))
            {
                await userManager.AddToRoleAsync(user, role);
            }
        }

        return user;
    }

    private static async Task<BusinessProfile> EnsureBusinessAsync(
        ApplicationDbContext db,
        ApplicationUser user,
        string companyName,
        string businessType,
        string contactName,
        string phone,
        string mainAddress,
        string taxNumber,
        VerificationStatus status,
        string city,
        string district,
        string streetLine,
        string postalCode)
    {
        var existing = await db.BusinessProfiles.Include(b => b.Addresses).FirstOrDefaultAsync(b => b.UserId == user.Id);
        if (existing is not null)
            return existing;

        var profile = new BusinessProfile
        {
            UserId = user.Id,
            CompanyName = companyName,
            BusinessType = businessType,
            ContactPersonName = contactName,
            BusinessEmail = user.Email!,
            BusinessPhone = phone,
            MainAddress = mainAddress,
            TaxNumber = taxNumber,
            VerificationStatus = status,
            VerificationReviewNote = status == VerificationStatus.Approved ? "Akademik simülasyon kapsamında onaylandı." : null,
            VerificationReviewedAtUtc = status == VerificationStatus.Approved ? DateTime.UtcNow.AddDays(-10) : null
        };

        db.BusinessProfiles.Add(profile);
        await db.SaveChangesAsync();

        db.BusinessAddresses.Add(new BusinessAddress
        {
            BusinessProfileId = profile.Id,
            Title = "Merkez Depo / Şube",
            City = city,
            District = district,
            StreetLine = streetLine,
            PostalCode = postalCode,
            NormalizedKey = CurrencyHelper.NormalizeAddressKey(city, district, streetLine, postalCode),
            IsDefault = true,
            IsActive = true
        });
        await db.SaveChangesAsync();

        return profile;
    }
}
