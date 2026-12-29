using System.ComponentModel.DataAnnotations;
using BatchBuy.Data;
using BatchBuy.Enums;
using BatchBuy.Helpers;
using BatchBuy.Models;
using BatchBuy.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BatchBuy.Controllers;

[Authorize(Roles = "Seller")]
public class SellerController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly FileStorageService _fileStorage;
    private readonly DiscountService _discountService;
    private readonly DisputeRefundService _disputeRefundService;
    private readonly CampaignLifecycleService _lifecycleService;

    public SellerController(
        ApplicationDbContext db,
        UserManager<ApplicationUser> userManager,
        FileStorageService fileStorage,
        DiscountService discountService,
        DisputeRefundService disputeRefundService,
        CampaignLifecycleService lifecycleService)
    {
        _db = db;
        _userManager = userManager;
        _fileStorage = fileStorage;
        _discountService = discountService;
        _disputeRefundService = disputeRefundService;
        _lifecycleService = lifecycleService;
    }

    private async Task<BusinessProfile?> GetApprovedSellerBusinessAsync()
    {
        var uid = _userManager.GetUserId(User);
        if (string.IsNullOrEmpty(uid)) return null;
        return await _db.BusinessProfiles
            .Include(b => b.User)
            .FirstOrDefaultAsync(b => b.UserId == uid);
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var biz = await GetApprovedSellerBusinessAsync();
        if (biz is null) return RedirectToAction("Profile", "Business");

        var campaigns = await _db.Campaigns
            .Include(c => c.Product).ThenInclude(p => p.Images)
            .Include(c => c.MeasurementUnit)
            .Include(c => c.DiscountTiers)
            .Include(c => c.Orders).ThenInclude(o => o.Payments)
            .Where(c => c.SellerBusinessProfileId == biz.Id)
            .OrderByDescending(c => c.CreatedAtUtc)
            .ToListAsync();

        var productsCount = await _db.Products.CountAsync(p => p.SellerBusinessProfileId == biz.Id);
        var orders = campaigns.SelectMany(c => c.Orders).ToList();
        var heldTotal = orders.SelectMany(o => o.Payments).Where(p => p.Status is PaymentStatus.PaidAndHeld or PaymentStatus.ReleasePending).Sum(p => p.Amount);
        var pendingReleaseTotal = orders.SelectMany(o => o.Payments).Where(p => p.Status == PaymentStatus.ReleasePending).Sum(p => p.Amount);
        var releasedTotal = orders.SelectMany(o => o.Payments).Where(p => p.Status == PaymentStatus.ReleasedToSeller).Sum(p => p.ReleasedAmount ?? 0m);

        ViewBag.Business = biz;
        ViewBag.ProductsCount = productsCount;
        ViewBag.HeldTotal = heldTotal;
        ViewBag.PendingReleaseTotal = pendingReleaseTotal;
        ViewBag.ReleasedTotal = releasedTotal;
        return View(campaigns);
    }

    [HttpGet]
    public async Task<IActionResult> Products()
    {
        var biz = await GetApprovedSellerBusinessAsync();
        if (biz is null) return Challenge();

        var products = await _db.Products
            .Include(p => p.Category)
            .Include(p => p.MeasurementUnit)
            .Include(p => p.Images)
            .Where(p => p.SellerBusinessProfileId == biz.Id)
            .OrderByDescending(p => p.CreatedAtUtc)
            .ToListAsync();

        ViewBag.Categories = await _db.ProductCategories
            .Include(c => c.ParentCategory)
            .Where(c => c.IsActive)
            .OrderBy(c => c.ParentCategory != null ? c.ParentCategory.DisplayOrder : c.DisplayOrder)
            .ThenBy(c => c.ParentCategoryId.HasValue)
            .ThenBy(c => c.Name)
            .ToListAsync();
        ViewBag.ParentCategories = await _db.ProductCategories
            .Where(c => c.IsActive && c.ParentCategoryId == null)
            .OrderBy(c => c.DisplayOrder)
            .ToListAsync();
        ViewBag.Units = await _db.MeasurementUnits.Where(u => u.IsActive).OrderBy(u => u.Name).ToListAsync();
        ViewBag.Business = biz;
        return View(products);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddSubcategory(int parentCategoryId, string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            TempData["ErrorMessage"] = "Alt kategori adı zorunludur.";
            return RedirectToAction(nameof(Products));
        }

        var parent = await _db.ProductCategories.FirstOrDefaultAsync(c => c.Id == parentCategoryId && c.ParentCategoryId == null && c.IsActive);
        if (parent is null)
        {
            TempData["ErrorMessage"] = "Lütfen geçerli bir ana kategori seçiniz.";
            return RedirectToAction(nameof(Products));
        }

        var cleanName = name.Trim();
        var cleanSlug = GenerateSlug(cleanName);
        var exists = await _db.ProductCategories.AnyAsync(c =>
            c.Slug == cleanSlug || c.Name.ToLower() == cleanName.ToLower());
        if (exists)
        {
            TempData["ErrorMessage"] = $"'{cleanName}' kategorisi zaten mevcut.";
            return RedirectToAction(nameof(Products));
        }

        _db.ProductCategories.Add(new ProductCategory
        {
            ParentCategoryId = parent.Id,
            Name = cleanName,
            Slug = cleanSlug,
            IconClass = parent.IconClass,
            IsActive = true,
            DisplayOrder = await _db.ProductCategories.CountAsync(c => c.ParentCategoryId == parent.Id) + 1
        });
        await _db.SaveChangesAsync();
        TempData["SuccessMessage"] = $"'{cleanName}' alt kategorisi eklendi.";
        return RedirectToAction(nameof(Products));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddUnit(string name, string symbol)
    {
        if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(symbol))
        {
            TempData["ErrorMessage"] = "Birim adı ve sembolü zorunludur.";
            return RedirectToAction(nameof(Products));
        }

        var cleanName = name.Trim();
        var cleanSymbol = symbol.Trim().ToLowerInvariant();
        var exists = await _db.MeasurementUnits.AnyAsync(u =>
            u.Symbol.ToLower() == cleanSymbol || u.Name.ToLower() == cleanName.ToLower());
        if (exists)
        {
            TempData["ErrorMessage"] = $"'{cleanName} ({cleanSymbol})' birimi zaten mevcut.";
            return RedirectToAction(nameof(Products));
        }

        _db.MeasurementUnits.Add(new MeasurementUnit
        {
            Name = cleanName,
            Symbol = cleanSymbol,
            IsActive = true
        });
        await _db.SaveChangesAsync();
        TempData["SuccessMessage"] = $"'{cleanName} ({cleanSymbol})' birimi eklendi.";
        return RedirectToAction(nameof(Products));
    }

    public static string GenerateSlug(string text)
    {
        var s = text.Trim().ToLowerInvariant()
            .Replace('ç', 'c').Replace('ğ', 'g').Replace('ı', 'i')
            .Replace('ö', 'o').Replace('ş', 's').Replace('ü', 'u');
        var chars = s.Select(ch => char.IsLetterOrDigit(ch) ? ch : '-').ToArray();
        var raw = new string(chars);
        while (raw.Contains("--")) raw = raw.Replace("--", "-");
        return raw.Trim('-');
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateProduct(
        string name,
        int categoryId,
        int measurementUnitId,
        decimal referenceUnitPrice,
        string? brand,
        string? sku,
        string description,
        IFormFile? image)
    {
        var biz = await GetApprovedSellerBusinessAsync();
        if (biz is null || biz.VerificationStatus != VerificationStatus.Approved || !biz.User.IsActive)
        {
            TempData["ErrorMessage"] = "Ürün eklemek için işletme doğrulamanızın onaylanmış olması gerekir.";
            return RedirectToAction(nameof(Products));
        }

        if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(description) || referenceUnitPrice <= 0)
        {
            TempData["ErrorMessage"] = "Ürün adı, açıklaması ve pozitif referans fiyatı zorunludur.";
            return RedirectToAction(nameof(Products));
        }

        var product = new Product
        {
            SellerBusinessProfileId = biz.Id,
            CategoryId = categoryId,
            MeasurementUnitId = measurementUnitId,
            Name = name.Trim(),
            Brand = brand?.Trim(),
            Sku = sku?.Trim(),
            Description = description.Trim(),
            ReferenceUnitPrice = CurrencyHelper.RoundMoney(referenceUnitPrice),
            IsActive = true,
            CreatedAtUtc = DateTime.UtcNow
        };

        if (image is not null && image.Length > 0)
        {
            var saved = await _fileStorage.SaveProductImageAsync(image);
            if (!saved.Success)
            {
                TempData["ErrorMessage"] = saved.Error;
                return RedirectToAction(nameof(Products));
            }
            product.Images.Add(new ProductImage
            {
                StoredFileName = saved.StoredFileName!,
                OriginalFileName = Path.GetFileName(image.FileName),
                ContentType = saved.ContentType!,
                FileSizeBytes = saved.FileSize,
                SortOrder = 0,
                IsPrimary = true,
                IsActive = true
            });
        }

        _db.Products.Add(product);
        await _db.SaveChangesAsync();
        TempData["SuccessMessage"] = "Ürün başarıyla eklendi ve yayınlandı.";
        return RedirectToAction(nameof(Products));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UploadProductImage(int productId, IFormFile image)
    {
        var biz = await GetApprovedSellerBusinessAsync();
        if (biz is null) return Challenge();

        var product = await _db.Products.Include(p => p.Images).FirstOrDefaultAsync(p => p.Id == productId && p.SellerBusinessProfileId == biz.Id);
        if (product is null) return NotFound();

        if (product.Images.Count(i => i.IsActive) >= 5)
        {
            TempData["ErrorMessage"] = "Bir ürün için en fazla 5 görsel yüklenebilir.";
            return RedirectToAction(nameof(Products));
        }

        var saved = await _fileStorage.SaveProductImageAsync(image);
        if (!saved.Success)
        {
            TempData["ErrorMessage"] = saved.Error;
            return RedirectToAction(nameof(Products));
        }

        product.Images.Add(new ProductImage
        {
            StoredFileName = saved.StoredFileName!,
            OriginalFileName = Path.GetFileName(image.FileName),
            ContentType = saved.ContentType!,
            FileSizeBytes = saved.FileSize,
            SortOrder = product.Images.Count,
            IsPrimary = !product.Images.Any(i => i.IsPrimary && i.IsActive),
            IsActive = true
        });
        await _db.SaveChangesAsync();
        TempData["SuccessMessage"] = "Ürün görseli yüklendi.";
        return RedirectToAction(nameof(Products));
    }

    [HttpGet]
    public async Task<IActionResult> CreateCampaign()
    {
        var biz = await GetApprovedSellerBusinessAsync();
        if (biz is null) return Challenge();

        ViewBag.Products = await _db.Products
            .Include(p => p.MeasurementUnit)
            .Where(p => p.SellerBusinessProfileId == biz.Id && p.IsActive)
            .ToListAsync();
        ViewBag.Business = biz;
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateCampaign(
        int productId,
        string title,
        string description,
        decimal campaignUnitPrice,
        int availableStock,
        int minPurchaseQuantity,
        decimal baseDiscount,
        int? maxBuyers,
        BuyerCapMode? buyerCapMode,
        DateTime startTimeIstanbul,
        int durationDays,
        int finalWindowMinutes,
        int tier1Volume, decimal tier1Discount,
        int? tier2Volume, decimal? tier2Discount,
        int? tier3Volume, decimal? tier3Discount,
        bool publishNow = true)
    {
        var biz = await GetApprovedSellerBusinessAsync();
        if (biz is null || biz.VerificationStatus != VerificationStatus.Approved || !biz.User.IsActive)
        {
            TempData["ErrorMessage"] = "Kampanya oluşturmak için onaylı işletme hesabınız olmalıdır.";
            return RedirectToAction(nameof(Index));
        }

        var product = await _db.Products.FirstOrDefaultAsync(p => p.Id == productId && p.SellerBusinessProfileId == biz.Id && p.IsActive);
        if (product is null)
        {
            TempData["ErrorMessage"] = "Geçerli ve aktif bir ürün seçiniz.";
            return RedirectToAction(nameof(CreateCampaign));
        }

        if (availableStock <= 0 || minPurchaseQuantity <= 0 || campaignUnitPrice <= 0)
        {
            TempData["ErrorMessage"] = "Fiyat, stok ve minimum alım adedi sıfırdan büyük olmalıdır.";
            return RedirectToAction(nameof(CreateCampaign));
        }

        if (durationDays < 3 || durationDays > 7)
        {
            TempData["ErrorMessage"] = "Kampanya süresi 3 ile 7 tam gün arasında olmalıdır.";
            return RedirectToAction(nameof(CreateCampaign));
        }

        if (finalWindowMinutes is not (30 or 60))
        {
            TempData["ErrorMessage"] = "Son dakika penceresi 30 veya 60 dakika olmalıdır.";
            return RedirectToAction(nameof(CreateCampaign));
        }

        var tiers = new List<(int Volume, decimal Discount)> { (tier1Volume, tier1Discount) };
        if (tier2Volume.HasValue && tier2Discount.HasValue) tiers.Add((tier2Volume.Value, tier2Discount.Value));
        if (tier3Volume.HasValue && tier3Discount.HasValue) tiers.Add((tier3Volume.Value, tier3Discount.Value));

        var tierErrors = _discountService.ValidateTiers(baseDiscount, tiers);
        if (tierErrors.Any())
        {
            TempData["ErrorMessage"] = string.Join(" ", tierErrors);
            return RedirectToAction(nameof(CreateCampaign));
        }

        var startUtc = TurkeyTimeHelper.IstanbulToUtc(startTimeIstanbul);
        var now = DateTime.UtcNow;
        var initialStatus = CampaignStatus.Draft;
        DateTime? publishedAtUtc = null;
        if (publishNow)
        {
            publishedAtUtc = now;
            initialStatus = startUtc > now.AddMinutes(2) ? CampaignStatus.Scheduled : CampaignStatus.Active;
        }

        var campaign = new Campaign
        {
            SellerBusinessProfileId = biz.Id,
            ProductId = product.Id,
            MeasurementUnitId = product.MeasurementUnitId,
            Title = title.Trim(),
            Description = description.Trim(),
            CampaignUnitPrice = CurrencyHelper.RoundMoney(campaignUnitPrice),
            AvailableStock = availableStock,
            MinPurchaseQuantity = minPurchaseQuantity,
            BaseDiscount = CurrencyHelper.RoundMoney(baseDiscount),
            MaxBuyers = maxBuyers,
            BuyerCapMode = maxBuyers.HasValue ? (buyerCapMode ?? BuyerCapMode.ByBusinessId) : null,
            StartTimeUtc = startUtc,
            DurationDays = durationDays,
            FinalWindowMinutes = finalWindowMinutes,
            Status = initialStatus,
            PublishedAtUtc = publishedAtUtc,
            CreatedAtUtc = now,
            DiscountTiers = tiers.Select(t => new CampaignDiscountTier
            {
                RequiredVolume = t.Volume,
                DiscountPercentage = CurrencyHelper.RoundMoney(t.Discount)
            }).ToList()
        };

        _db.Campaigns.Add(campaign);
        await _db.SaveChangesAsync();

        TempData["SuccessMessage"] = publishNow
            ? $"Kampanya oluşturuldu ve yayınlandı. Durum: {campaign.Status.ToTurkishLabel()}."
            : "Kampanya taslak olarak oluşturuldu. Kontrol ettikten sonra yayınlayabilirsiniz.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> PublishCampaign(int id)
    {
        var biz = await GetApprovedSellerBusinessAsync();
        if (biz is null || biz.VerificationStatus != VerificationStatus.Approved || !biz.User.IsActive)
        {
            TempData["ErrorMessage"] = "Kampanya yayınlamak için onaylı işletme ve aktif satıcı hesabınız olmalıdır.";
            return RedirectToAction(nameof(Index));
        }

        var campaign = await _db.Campaigns
            .Include(c => c.Product)
            .Include(c => c.DiscountTiers)
            .FirstOrDefaultAsync(c => c.Id == id && c.SellerBusinessProfileId == biz.Id);

        if (campaign is null) return NotFound();
        if (campaign.Status != CampaignStatus.Draft)
        {
            TempData["ErrorMessage"] = "Yalnızca taslak durumundaki kampanyalar yayınlanabilir.";
            return RedirectToAction(nameof(Index));
        }

        if (!campaign.Product.IsActive)
        {
            TempData["ErrorMessage"] = "Ürün aktif olmadığı için kampanya yayınlanamaz.";
            return RedirectToAction(nameof(Index));
        }

        var now = DateTime.UtcNow;
        if (campaign.EndTimeUtc <= now)
        {
            TempData["ErrorMessage"] = "Bitiş zamanı geçmiş kampanya yayınlanamaz.";
            return RedirectToAction(nameof(Index));
        }

        campaign.PublishedAtUtc = now;
        campaign.Status = campaign.StartTimeUtc > now ? CampaignStatus.Scheduled : CampaignStatus.Active;
        campaign.UpdatedAtUtc = now;
        await _db.SaveChangesAsync();

        TempData["SuccessMessage"] = $"Kampanya yayınlandı. Yeni durum: {campaign.Status.ToTurkishLabel()}.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateCampaignDescription(int id, string description)
    {
        var biz = await GetApprovedSellerBusinessAsync();
        if (biz is null) return Challenge();

        if (string.IsNullOrWhiteSpace(description))
        {
            TempData["ErrorMessage"] = "Kampanya açıklaması boş bırakılamaz.";
            return RedirectToAction(nameof(Index));
        }

        var campaign = await _db.Campaigns.FirstOrDefaultAsync(c => c.Id == id && c.SellerBusinessProfileId == biz.Id);
        if (campaign is null) return NotFound();

        if (campaign.Status is CampaignStatus.Settled or CampaignStatus.Cancelled)
        {
            TempData["ErrorMessage"] = "Sonuçlanmış veya iptal edilmiş kampanyaların açıklaması güncellenemez.";
            return RedirectToAction(nameof(Index));
        }

        campaign.Description = description.Trim();
        campaign.UpdatedAtUtc = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        TempData["SuccessMessage"] = "Kampanya açıklaması güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CancelCampaign(int id, string reason)
    {
        var biz = await GetApprovedSellerBusinessAsync();
        var user = await _userManager.GetUserAsync(User);
        if (biz is null || user is null) return Challenge();

        var result = await _disputeRefundService.CancelCampaignByAdminOrSellerAsync(
            id, user.Id, user.Email!, isAdmin: false, sellerBusinessProfileId: biz.Id, reason);

        TempData[result.Success ? "SuccessMessage" : "ErrorMessage"] = result.Message;
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Orders()
    {
        var biz = await GetApprovedSellerBusinessAsync();
        if (biz is null) return Challenge();

        var orders = await _db.CampaignOrders
            .Include(o => o.Campaign).ThenInclude(c => c.Product).ThenInclude(p => p.Images)
            .Include(o => o.Campaign).ThenInclude(c => c.MeasurementUnit)
            .Include(o => o.BusinessProfile)
            .Include(o => o.Payments)
            .Include(o => o.Shipment)
            .Include(o => o.Dispute).ThenInclude(d => d!.SellerResponse)
            .Where(o => o.Campaign.SellerBusinessProfileId == biz.Id
                        && o.Status != OrderStatus.Reserved
                        && o.Status != OrderStatus.AwaitingPayment)
            .OrderByDescending(o => o.CreatedAtUtc)
            .ToListAsync();

        return View(orders);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkProcessing(int orderId)
    {
        var biz = await GetApprovedSellerBusinessAsync();
        var user = await _userManager.GetUserAsync(User);
        if (biz is null || user is null) return Challenge();

        var order = await _db.CampaignOrders
            .Include(o => o.Campaign)
            .Include(o => o.BusinessProfile)
            .FirstOrDefaultAsync(o => o.Id == orderId && o.Campaign.SellerBusinessProfileId == biz.Id);

        if (order is null) return NotFound();
        if (order.Status != OrderStatus.Paid)
        {
            TempData["ErrorMessage"] = "Yalnızca 'Sipariş Alındı' durumundaki siparişler hazırlanmaya alınabilir.";
            return RedirectToAction(nameof(Orders));
        }

        var now = DateTime.UtcNow;
        var prev = order.Status;
        order.Status = OrderStatus.Processing;
        order.ProcessingAtUtc = now;
        order.UpdatedAtUtc = now;

        _db.OrderStatusHistories.Add(new OrderStatusHistory
        {
            CampaignOrderId = order.Id,
            PreviousStatus = prev,
            NewStatus = OrderStatus.Processing,
            ChangedByUserId = user.Id,
            ActorRole = "Seller",
            Note = "Satıcı sipariş hazırlığına başladı.",
            CreatedAtUtc = now
        });

        _db.Notifications.Add(new Notification
        {
            UserId = order.BusinessProfile.UserId,
            Type = NotificationType.OrderShipped,
            Title = "Siparişiniz Hazırlanıyor",
            Message = $"#{order.Id} numaralı siparişiniz satıcı tarafından hazırlanmaya başlandı.",
            TargetUrl = $"/Buyer/OrderDetails/{order.Id}",
            CreatedAtUtc = now
        });

        await _db.SaveChangesAsync();
        TempData["SuccessMessage"] = $"#{order.Id} numaralı sipariş hazırlanıyor durumuna alındı.";
        return RedirectToAction(nameof(Orders));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkPacked(int orderId)
    {
        var biz = await GetApprovedSellerBusinessAsync();
        var user = await _userManager.GetUserAsync(User);
        if (biz is null || user is null) return Challenge();

        var order = await _db.CampaignOrders
            .Include(o => o.Campaign)
            .Include(o => o.BusinessProfile)
            .FirstOrDefaultAsync(o => o.Id == orderId && o.Campaign.SellerBusinessProfileId == biz.Id);

        if (order is null) return NotFound();
        if (order.Campaign.Status != CampaignStatus.Settled)
        {
            TempData["ErrorMessage"] = "Paketleme yalnızca sonuçlanmış kampanyalarda yapılabilir.";
            return RedirectToAction(nameof(Orders));
        }

        if (order.Status != OrderStatus.Processing)
        {
            TempData["ErrorMessage"] = "Paketleme için sipariş önce 'Hazırlanıyor' aşamasında olmalıdır.";
            return RedirectToAction(nameof(Orders));
        }

        var now = DateTime.UtcNow;
        var prev = order.Status;
        order.Status = OrderStatus.Packed;
        order.PackedAtUtc = now;
        order.UpdatedAtUtc = now;

        _db.OrderStatusHistories.Add(new OrderStatusHistory
        {
            CampaignOrderId = order.Id,
            PreviousStatus = prev,
            NewStatus = OrderStatus.Packed,
            ChangedByUserId = user.Id,
            ActorRole = "Seller",
            Note = "Sipariş paketlendi, kargoya verilmeye hazır.",
            CreatedAtUtc = now
        });

        _db.Notifications.Add(new Notification
        {
            UserId = order.BusinessProfile.UserId,
            Type = NotificationType.OrderShipped,
            Title = "Siparişiniz Paketlendi",
            Message = $"#{order.Id} numaralı siparişiniz paketlendi ve kargoya verilmek üzere hazır.",
            TargetUrl = $"/Buyer/OrderDetails/{order.Id}",
            CreatedAtUtc = now
        });

        await _db.SaveChangesAsync();
        TempData["SuccessMessage"] = $"#{order.Id} numaralı sipariş paketlendi olarak işaretlendi.";
        return RedirectToAction(nameof(Orders));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ShipOrder(int orderId, string? carrierName, string? trackingNumber, DateTime? shippedDate, string? notes)
    {
        var biz = await GetApprovedSellerBusinessAsync();
        var user = await _userManager.GetUserAsync(User);
        if (biz is null || user is null) return Challenge();

        var order = await _db.CampaignOrders
            .Include(o => o.Campaign)
            .Include(o => o.BusinessProfile)
            .Include(o => o.Shipment)
            .FirstOrDefaultAsync(o => o.Id == orderId && o.Campaign.SellerBusinessProfileId == biz.Id);

        if (order is null) return NotFound();
        if (order.Status is not (OrderStatus.Processing or OrderStatus.Packed))
        {
            TempData["ErrorMessage"] = "Kargoya verilmeden önce sipariş 'Hazırlanıyor' aşamasında olmalıdır.";
            return RedirectToAction(nameof(Orders));
        }

        var now = DateTime.UtcNow;
        var shippedUtc = shippedDate.HasValue
            ? TurkeyTimeHelper.IstanbulToUtc(shippedDate.Value)
            : now;

        var safeCarrier = string.IsNullOrWhiteSpace(carrierName) ? "İç Teslimat" : carrierName.Trim();
        var safeTracking = string.IsNullOrWhiteSpace(trackingNumber) ? $"BB-{order.Id:D6}" : trackingNumber.Trim();

        if (order.Shipment is null)
        {
            _db.Shipments.Add(new Shipment
            {
                CampaignOrderId = order.Id,
                CarrierName = safeCarrier,
                TrackingNumber = safeTracking,
                ShippedAtUtc = shippedUtc,
                Notes = notes?.Trim()
            });
        }
        else
        {
            order.Shipment.CarrierName = safeCarrier;
            order.Shipment.TrackingNumber = safeTracking;
            order.Shipment.ShippedAtUtc = shippedUtc;
            order.Shipment.Notes = notes?.Trim();
            order.Shipment.UpdatedAtUtc = now;
        }

        var prev = order.Status;
        order.Status = OrderStatus.Shipped;
        order.ShippedAtUtc = shippedUtc;
        order.UpdatedAtUtc = now;

        _db.OrderStatusHistories.Add(new OrderStatusHistory
        {
            CampaignOrderId = order.Id,
            PreviousStatus = prev,
            NewStatus = OrderStatus.Shipped,
            ChangedByUserId = user.Id,
            ActorRole = "Seller",
            Note = string.IsNullOrWhiteSpace(notes) ? "Sipariş kargoya verildi." : notes.Trim(),
            CreatedAtUtc = now
        });

        _db.Notifications.Add(new Notification
        {
            UserId = order.BusinessProfile.UserId,
            Type = NotificationType.OrderShipped,
            Title = "Siparişiniz Kargoya Verildi",
            Message = $"#{order.Id} numaralı siparişiniz kargoya verildi.",
            TargetUrl = $"/Buyer/OrderDetails/{order.Id}",
            CreatedAtUtc = now
        });

        await _db.SaveChangesAsync();
        TempData["SuccessMessage"] = $"#{order.Id} numaralı sipariş kargoya verildi.";
        return RedirectToAction(nameof(Orders));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkDelivered(int orderId)
    {
        var biz = await GetApprovedSellerBusinessAsync();
        var user = await _userManager.GetUserAsync(User);
        if (biz is null || user is null) return Challenge();

        var order = await _db.CampaignOrders
            .Include(o => o.BusinessProfile)
            .Include(o => o.CashbackTransaction)
            .Include(o => o.Payments)
            .FirstOrDefaultAsync(o => o.Id == orderId && o.Campaign.SellerBusinessProfileId == biz.Id);

        if (order is null) return NotFound();
        if (order.Status != OrderStatus.Shipped)
        {
            TempData["ErrorMessage"] = "Yalnızca 'Kargoya Verildi' durumundaki siparişler teslim edildi olarak işaretlenebilir.";
            return RedirectToAction(nameof(Orders));
        }

        var now = DateTime.UtcNow;
        var prev = order.Status;
        order.DeliveredAtUtc = now;
        order.Status = OrderStatus.Delivered;
        order.CompletedAtUtc = now;
        order.UpdatedAtUtc = now;

        _db.OrderStatusHistories.Add(new OrderStatusHistory
        {
            CampaignOrderId = order.Id,
            PreviousStatus = prev,
            NewStatus = OrderStatus.Delivered,
            ChangedByUserId = user.Id,
            ActorRole = "Seller",
            Note = "Sipariş alıcıya teslim edildi.",
            CreatedAtUtc = now
        });

        if (order.CashbackTransaction is { Status: CashbackStatus.Pending } cb)
        {
            cb.Status = CashbackStatus.Completed;
            cb.CompletedAtUtc = now;
        }

        var held = order.Payments.FirstOrDefault(p => p.Status == PaymentStatus.PaidAndHeld);
        if (held is not null)
        {
            var completedCb = order.CashbackTransaction?.Status == CashbackStatus.Completed ? order.CashbackTransaction.Amount : 0m;
            var net = Math.Max(0m, CurrencyHelper.RoundMoney(order.InitialAmountPaid - completedCb));
            held.Status = PaymentStatus.ReleasedToSeller;
            held.ReleasedAmount = net;
            held.ReleasedAtUtc = now;
            held.ReleasedByUserId = user.Id;
        }

        _db.Notifications.Add(new Notification
        {
            UserId = order.BusinessProfile.UserId,
            Type = NotificationType.OrderShipped,
            Title = "Siparişiniz Teslim Edildi",
            Message = $"#{order.Id} numaralı siparişiniz teslim edildi olarak güncellendi.",
            TargetUrl = $"/Buyer/OrderDetails/{order.Id}",
            CreatedAtUtc = now
        });

        await _db.SaveChangesAsync();
        TempData["SuccessMessage"] = $"#{order.Id} numaralı sipariş teslim edildi olarak işaretlendi.";
        return RedirectToAction(nameof(Orders));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RespondDispute(int disputeId, string message)
    {
        var biz = await GetApprovedSellerBusinessAsync();
        var user = await _userManager.GetUserAsync(User);
        if (biz is null || user is null) return Challenge();

        if (string.IsNullOrWhiteSpace(message))
        {
            TempData["ErrorMessage"] = "Yanıt metni zorunludur.";
            return RedirectToAction(nameof(Orders));
        }

        var dispute = await _db.Disputes
            .Include(d => d.SellerResponse)
            .Include(d => d.CampaignOrder).ThenInclude(o => o.Campaign)
            .FirstOrDefaultAsync(d => d.Id == disputeId && d.CampaignOrder.Campaign.SellerBusinessProfileId == biz.Id);

        if (dispute is null) return NotFound();
        if (dispute.SellerResponse is not null)
        {
            TempData["ErrorMessage"] = "Bir itiraza yalnızca bir kez yanıt verilebilir.";
            return RedirectToAction(nameof(Orders));
        }

        _db.DisputeResponses.Add(new DisputeResponse
        {
            DisputeId = dispute.Id,
            RespondedByUserId = user.Id,
            Message = message.Trim(),
            CreatedAtUtc = DateTime.UtcNow
        });
        await _db.SaveChangesAsync();

        TempData["SuccessMessage"] = "İtiraz yanıtınız yönetici incelemesine eklendi.";
        return RedirectToAction(nameof(Orders));
    }
}
