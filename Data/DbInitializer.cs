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
            new { Name = "Fırıncılık Ürünleri", Slug = "firincilik-urunleri", Icon = "bi-shop", Order = 2, Desc = "Un, maya, kakao ve pastacılık hammaddeleri." },
            new { Name = "Gıda ve Kuru Malzemeler", Slug = "gida-ve-kuru-malzemeler", Icon = "bi-basket2", Order = 3, Desc = "Bakliyat, yağ, sos ve toplu tüketim gıda ürünleri." },
            new { Name = "Ambalaj Ürünleri", Slug = "ambalaj-urunleri", Icon = "bi-box-seam", Order = 4, Desc = "Karton bardak, paket servis kutuları ve hijyenik ambalajlar." },
            new { Name = "Süt ve Süt Ürünleri", Slug = "sut-ve-sut-urunleri", Icon = "bi-droplet", Order = 5, Desc = "Barista sütü, krema ve peynir çeşitleri." },
            new { Name = "İçecekler", Slug = "icecekler", Icon = "bi-cup-straw", Order = 6, Desc = "Şuruplar, soğuk içecekler ve doğal maden suları." }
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

        // Seller applications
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

        // 5. Seed Products (only if none exist yet)
        if (!await db.Products.AnyAsync())
        {
            var catCoffee = await db.ProductCategories.FirstAsync(c => c.Slug == "kahve-ve-cay");
            var catBakery = await db.ProductCategories.FirstAsync(c => c.Slug == "firincilik-urunleri");
            var catPack = await db.ProductCategories.FirstAsync(c => c.Slug == "ambalaj-urunleri");
            var catMilk = await db.ProductCategories.FirstAsync(c => c.Slug == "sut-ve-sut-urunleri");

            var unitKg = await db.MeasurementUnits.FirstAsync(u => u.Symbol == "kg");
            var unitKoli = await db.MeasurementUnits.FirstAsync(u => u.Symbol == "koli");
            var unitCuval = await db.MeasurementUnits.FirstAsync(u => u.Symbol == "çuval");

            var pCoffee = new Product
            {
                SellerBusinessProfileId = sellerBiz.Id,
                CategoryId = catCoffee.Id,
                MeasurementUnitId = unitKg.Id,
                Name = "Brezilya Arabica Espresso Çekirdek Kahve (Orta Kavrum)",
                Brand = "Anadolu Roast",
                Sku = "AR-ESP-001",
                Description = "Kafeler ve zincir işletmeler için dengeli gövdeli, çikolata ve fındık notalı taze kavrulmuş %100 Arabica çekirdek kahve.",
                ReferenceUnitPrice = 620.00m,
                IsActive = true
            };

            var pCup = new Product
            {
                SellerBusinessProfileId = sellerBiz.Id,
                CategoryId = catPack.Id,
                MeasurementUnitId = unitKoli.Id,
                Name = "Çift Duvarlı 8 oz Karton Bardak (1000'li Koli)",
                Brand = "EkoPaket",
                Sku = "EP-KRT-008",
                Description = "Sıcak içecek servisi için ısı yalıtımlı, baskısız kraft çift duvarlı karton bardak. Koli içi 1000 adet.",
                ReferenceUnitPrice = 1450.00m,
                IsActive = true
            };

            var pFlour = new Product
            {
                SellerBusinessProfileId = sellerBiz.Id,
                CategoryId = catBakery.Id,
                MeasurementUnitId = unitCuval.Id,
                Name = "Tip 550 Profesyonel Pastacılık Unu (25 kg Çuval)",
                Brand = "AltınBaşak",
                Sku = "AB-UN-025",
                Description = "Kruvasan, brioche ve artisan ekmek üretimi için yüksek proteinli profesyonel buğday unu.",
                ReferenceUnitPrice = 690.00m,
                IsActive = true
            };

            var pMilk = new Product
            {
                SellerBusinessProfileId = sellerBiz.Id,
                CategoryId = catMilk.Id,
                MeasurementUnitId = unitKoli.Id,
                Name = "Barista Sütü %3,5 Yağlı (12 x 1 Litre Koli)",
                Brand = "SütEvi",
                Sku = "SE-BRT-012",
                Description = "Latte art için ideal köpük performansı sağlayan tam yağlı profesyonel barista sütü.",
                ReferenceUnitPrice = 540.00m,
                IsActive = true
            };

            db.Products.AddRange(pCoffee, pCup, pFlour, pMilk);
            await db.SaveChangesAsync();

            var now = DateTime.UtcNow;

            // 6. Seed Campaigns covering Active (Day 1), Scheduled, Settled, Draft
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
                StartTimeUtc = now.AddHours(-6), // Day 1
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
                StartTimeUtc = now.AddHours(-84), // Closing soon (< 48h left)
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

            // Seed paid orders on activeCoffee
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

            // Seed settled orders on settledMilk (ready for seller fulfillment demo!)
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
