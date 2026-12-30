using BatchBuy.Enums;
using BatchBuy.Helpers;
using BatchBuy.Models;
using BatchBuy.Services;

namespace BatchBuy.Tests;

public class DomainRulesTests
{
    private readonly DiscountService _discountService = new();

    [Theory]
    [InlineData(10, 10, true)]
    [InlineData(20, 10, true)]
    [InlineData(30, 10, true)]
    [InlineData(11, 10, false)]
    [InlineData(15, 10, false)]
    [InlineData(19, 10, false)]
    [InlineData(0, 10, false)]
    public void QuantityIncrement_ValidatesCorrectly(int quantity, int minPurchase, bool expected)
    {
        Assert.Equal(expected, _discountService.IsValidQuantityIncrement(quantity, minPurchase));
    }

    [Fact]
    public void MaxValidSinglePurchase_Stock103Min10_Returns100()
    {
        Assert.Equal(100, _discountService.GetMaxValidSinglePurchase(103, 10));
        Assert.Equal(0, _discountService.GetMaxValidSinglePurchase(9, 10));
    }

    [Fact]
    public void TierValidation_RejectsInvalidAndAcceptsValid()
    {
        var valid = _discountService.ValidateTiers(5m, new[] { (50, 10m), (150, 15m), (300, 22m) });
        Assert.Empty(valid);

        var nonAscending = _discountService.ValidateTiers(5m, new[] { (100, 10m), (50, 15m) });
        Assert.NotEmpty(nonAscending);

        var belowBase = _discountService.ValidateTiers(10m, new[] { (50, 8m) });
        Assert.NotEmpty(belowBase);

        var decreasingDiscount = _discountService.ValidateTiers(5m, new[] { (50, 15m), (100, 12m) });
        Assert.NotEmpty(decreasingDiscount);

        var hundredPercent = _discountService.ValidateTiers(5m, new[] { (50, 100m) });
        Assert.NotEmpty(hundredPercent);
    }

    [Fact]
    public void DetermineFinalDiscount_UsesHighestReachedTierOrBase()
    {
        var tiers = new List<CampaignDiscountTier>
        {
            new() { RequiredVolume = 50, DiscountPercentage = 10m },
            new() { RequiredVolume = 150, DiscountPercentage = 15m },
            new() { RequiredVolume = 300, DiscountPercentage = 22m }
        };

        Assert.Equal(5m, _discountService.DetermineFinalDiscount(5m, 40, tiers));
        Assert.Equal(10m, _discountService.DetermineFinalDiscount(5m, 50, tiers));
        Assert.Equal(15m, _discountService.DetermineFinalDiscount(5m, 200, tiers));
        Assert.Equal(22m, _discountService.DetermineFinalDiscount(5m, 500, tiers));
    }

    [Fact]
    public void ProgressBar_CapsAt100AndUsesCorrectColors()
    {
        Assert.Equal(0, _discountService.CalculateProgressPercent(0, 200));
        Assert.Equal(100, _discountService.CalculateProgressPercent(250, 200));
        Assert.Equal("bg-danger", _discountService.GetProgressBarCssClass(24));
        Assert.Equal("bb-progress-orange", _discountService.GetProgressBarCssClass(25));
        Assert.Equal("bg-warning", _discountService.GetProgressBarCssClass(50));
        Assert.Equal("bg-success", _discountService.GetProgressBarCssClass(80));
    }

    [Fact]
    public void CampaignPhase_BoundariesWorkProperly()
    {
        var start = new DateTime(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);
        var campaign = new Campaign
        {
            StartTimeUtc = start,
            DurationDays = 4,
            FinalWindowMinutes = 60
        };

        Assert.Equal(CampaignPhase.NotStarted, _discountService.GetCampaignPhase(campaign, start.AddMinutes(-1)));
        Assert.Equal(CampaignPhase.Day1, _discountService.GetCampaignPhase(campaign, start.AddHours(1)));
        Assert.Equal(CampaignPhase.Day2, _discountService.GetCampaignPhase(campaign, start.AddHours(25)));
        Assert.Equal(CampaignPhase.Immediate, _discountService.GetCampaignPhase(campaign, start.AddHours(50)));
        Assert.Equal(CampaignPhase.FinalWindow, _discountService.GetCampaignPhase(campaign, start.AddDays(4).AddMinutes(-30)));
        Assert.Equal(CampaignPhase.Ended, _discountService.GetCampaignPhase(campaign, start.AddDays(4)));
    }

    [Fact]
    public void CurrencyHelper_TurkishFormattingAndParsing()
    {
        Assert.Equal("1.250,00 ₺", CurrencyHelper.FormatTry(1250m));
        Assert.Equal(570.00m, CurrencyHelper.CalculateAmount(1, 600m, 5m));

        Assert.True(CurrencyHelper.TryParseTurkishDecimal("1.250,75", out var parsed1));
        Assert.Equal(1250.75m, parsed1);

        Assert.True(CurrencyHelper.TryParseTurkishDecimal("99,50", out var parsed2));
        Assert.Equal(99.50m, parsed2);

        Assert.False(CurrencyHelper.TryParseTurkishDecimal("abc", out _));
    }

    [Fact]
    public void AddressNormalization_RespectsTurkishCulture()
    {
        var key1 = CurrencyHelper.NormalizeAddressKey("istanbul", "kadıköy", "  Moda   Cad. 10 ", "34710");
        var key2 = CurrencyHelper.NormalizeAddressKey("İSTANBUL", "KADIKÖY", "MODA CAD. 10", "34710");
        Assert.Equal(key1, key2);
    }

    [Fact]
    public void TurkeyTimeHelper_RoundTripsUtcAndIstanbul()
    {
        var istanbul = new DateTime(2026, 12, 23, 15, 30, 0);
        var utc = TurkeyTimeHelper.IstanbulToUtc(istanbul);
        Assert.Equal(12, utc.Hour); // UTC+3
        var back = TurkeyTimeHelper.UtcToIstanbul(utc);
        Assert.Equal(15, back.Hour);
    }

    [Fact]
    public void FileSignatureValidation_DetectsFakeHeaders()
    {
        byte[] validPng = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00, 0x00, 0x00, 0x00 };
        byte[] validPdf = { 0x25, 0x50, 0x44, 0x46, 0x2D, 0x31, 0x2E, 0x34 };
        byte[] fakePng = { 0x4D, 0x5A, 0x90, 0x00, 0x03, 0x00, 0x00, 0x00 };

        Assert.True(FileStorageService.HasValidSignature(".png", validPng, validPng.Length));
        Assert.True(FileStorageService.HasValidSignature(".pdf", validPdf, validPdf.Length));
        Assert.False(FileStorageService.HasValidSignature(".png", fakePng, fakePng.Length));
    }

    [Fact]
    public void CashbackCalculation_RoundingAwayFromZero()
    {
        var initialPaid = CurrencyHelper.CalculateAmount(10, 600m, 5m); // 5700.00
        var finalAt22 = CurrencyHelper.CalculateAmount(10, 600m, 22m); // 4680.00
        var cashback = Math.Max(0m, CurrencyHelper.RoundMoney(initialPaid - finalAt22));
        Assert.Equal(1020.00m, cashback);
    }

    [Fact]
    public void EnumDisplayHelper_ProvidesTurkishLabels()
    {
        Assert.Equal("Planlandı", CampaignStatus.Scheduled.ToTurkishLabel());
        Assert.Equal("Ödendi", PaymentStatus.PaidAndHeld.ToTurkishLabel());
        Assert.Equal("Sipariş Alındı", OrderStatus.Paid.ToTurkishLabel());
        Assert.Equal("Teslim Edildi", OrderStatus.Completed.ToTurkishLabel());
        Assert.Equal("Ek Bilgi Gerekli", VerificationStatus.MoreInformationRequired.ToTurkishLabel());
    }

    [Fact]
    public void DynamicDiscount_UpdatesImmediatelyWhenTierTargetReached()
    {
        var tiers = new List<CampaignDiscountTier>
        {
            new() { RequiredVolume = 10, DiscountPercentage = 3m },
            new() { RequiredVolume = 25, DiscountPercentage = 6m },
            new() { RequiredVolume = 50, DiscountPercentage = 10m }
        };

        var beforeFirst = new Campaign { BaseDiscount = 1m, TotalPaidQuantity = 5, DiscountTiers = tiers };
        var atFirst = new Campaign { BaseDiscount = 1m, TotalPaidQuantity = 10, DiscountTiers = tiers };
        var atSecond = new Campaign { BaseDiscount = 1m, TotalPaidQuantity = 25, DiscountTiers = tiers };
        var atHighest = new Campaign { BaseDiscount = 1m, TotalPaidQuantity = 50, DiscountTiers = tiers };

        Assert.Equal(1m, _discountService.GetCurrentActiveDiscount(beforeFirst));
        Assert.Equal(3m, _discountService.GetCurrentActiveDiscount(atFirst));
        Assert.Equal(6m, _discountService.GetCurrentActiveDiscount(atSecond));
        Assert.Equal(10m, _discountService.GetCurrentActiveDiscount(atHighest));
    }

    [Fact]
    public void DynamicDiscount_SingleLargePurchase_JumpsAcrossMultipleTiersForNextBuyer()
    {
        var tiers = new List<CampaignDiscountTier>
        {
            new() { RequiredVolume = 20, DiscountPercentage = 8m },
            new() { RequiredVolume = 50, DiscountPercentage = 12m },
            new() { RequiredVolume = 80, DiscountPercentage = 15m },
            new() { RequiredVolume = 100, DiscountPercentage = 16m }
        };

        // First order of 80 sees 0 paid volume -> locks in 5%
        var campaignBefore = new Campaign { BaseDiscount = 5m, TotalPaidQuantity = 0, DiscountTiers = tiers };
        Assert.Equal(5m, _discountService.GetCurrentActiveDiscount(campaignBefore));

        // After first order of 80 is paid -> next buyer immediately gets 15%
        var campaignAfter = new Campaign { BaseDiscount = 5m, TotalPaidQuantity = 80, DiscountTiers = tiers };
        Assert.Equal(15m, _discountService.GetCurrentActiveDiscount(campaignAfter));
    }

    [Theory]
    [InlineData(OrderStatus.Paid, true)]
    [InlineData(OrderStatus.Processing, true)]
    [InlineData(OrderStatus.Packed, true)]
    [InlineData(OrderStatus.Shipped, true)]
    [InlineData(OrderStatus.Delivered, true)]
    [InlineData(OrderStatus.Completed, true)]
    [InlineData(OrderStatus.Disputed, true)]
    [InlineData(OrderStatus.Reserved, false)]
    [InlineData(OrderStatus.AwaitingPayment, false)]
    [InlineData(OrderStatus.Expired, false)]
    [InlineData(OrderStatus.Cancelled, false)]
    public void CampaignQueryService_IsPaidOrderStatus_CountsOnlyValidPostPaymentStatuses(OrderStatus status, bool expected)
    {
        Assert.Equal(expected, CampaignQueryService.IsPaidOrderStatus(status));
    }

    [Fact]
    public void CampaignQueryService_MapToCard_IsolatesCampaignVolumesAndUsesDynamicDiscount()
    {
        var queryService = new CampaignQueryService(null!, _discountService);
        var now = new DateTime(2026, 12, 30, 12, 0, 0, DateTimeKind.Utc);
        var unit = new MeasurementUnit { Name = "Kg", Symbol = "kg" };
        var cat = new ProductCategory { Name = "Kahve", Slug = "kahve" };
        var seller = new BusinessProfile { CompanyName = "Metro", User = new ApplicationUser { IsActive = true } };
        var product = new Product { Name = "Kahve Çekirdeği", Category = cat, ReferenceUnitPrice = 100m, IsActive = true };

        var campaignA = new Campaign
        {
            Id = 1,
            Title = "Kampanya A",
            Product = product,
            SellerBusinessProfile = seller,
            MeasurementUnit = unit,
            CampaignUnitPrice = 100m,
            AvailableStock = 100,
            MinPurchaseQuantity = 10,
            BaseDiscount = 5m,
            StartTimeUtc = now.AddHours(-2),
            DurationDays = 4,
            Status = CampaignStatus.Active,
            DiscountTiers = new List<CampaignDiscountTier>
            {
                new() { RequiredVolume = 20, DiscountPercentage = 10m },
                new() { RequiredVolume = 50, DiscountPercentage = 15m }
            },
            Orders = new List<CampaignOrder>
            {
                new() { BusinessProfileId = 1, Quantity = 30, Status = OrderStatus.Packed },
                new() { BusinessProfileId = 2, Quantity = 40, Status = OrderStatus.Reserved },
                new() { BusinessProfileId = 3, Quantity = 50, Status = OrderStatus.Expired },
                new() { BusinessProfileId = 4, Quantity = 50, Status = OrderStatus.Cancelled }
            }
        };

        var campaignB = new Campaign
        {
            Id = 2,
            Title = "Kampanya B",
            Product = product,
            SellerBusinessProfile = seller,
            MeasurementUnit = unit,
            CampaignUnitPrice = 100m,
            AvailableStock = 50,
            MinPurchaseQuantity = 10,
            BaseDiscount = 3m,
            StartTimeUtc = now.AddHours(-2),
            DurationDays = 4,
            Status = CampaignStatus.Active,
            DiscountTiers = new List<CampaignDiscountTier>
            {
                new() { RequiredVolume = 25, DiscountPercentage = 12m }
            },
            Orders = new List<CampaignOrder>
            {
                new() { BusinessProfileId = 5, Quantity = 60, Status = OrderStatus.Paid }
            }
        };

        var cardA = queryService.MapToCard(campaignA, now);
        var cardB = queryService.MapToCard(campaignB, now);

        // Campaign A counts ONLY the 30 Packed units -> 10% dynamic discount, 70 remaining, 1 buyer
        Assert.Equal(30, cardA.PaidVolume);
        Assert.Equal(10m, cardA.BaseDiscount);
        Assert.Equal(90m, cardA.BaseDiscountPrice);
        Assert.Equal(70, cardA.StockRemaining);
        Assert.Equal(1, cardA.PaidBuyerCount);

        // Campaign B is completely independent -> 60 Paid units -> 12% dynamic discount, stock floored at 0
        Assert.Equal(60, cardB.PaidVolume);
        Assert.Equal(12m, cardB.BaseDiscount);
        Assert.Equal(88m, cardB.BaseDiscountPrice);
        Assert.Equal(0, cardB.StockRemaining);
        Assert.Equal(1, cardB.PaidBuyerCount);
    }

    [Fact]
    public void PasswordService_FormatIdentityErrors_LocalizesTurkishMessages()
    {
        var errors = new[]
        {
            new Microsoft.AspNetCore.Identity.IdentityError { Code = "PasswordMismatch", Description = "Incorrect password." },
            new Microsoft.AspNetCore.Identity.IdentityError { Code = "PasswordTooShort", Description = "Too short." }
        };

        var formatted = PasswordService.FormatIdentityErrors(errors);
        Assert.Contains("Mevcut şifreniz hatalı.", formatted);
        Assert.Contains("Yeni şifre yeterince uzun değil.", formatted);
    }
}
