using BatchBuy.Data;
using BatchBuy.Enums;
using BatchBuy.Helpers;
using BatchBuy.Models;
using Microsoft.EntityFrameworkCore;

namespace BatchBuy.Services;

public record ProductActionResult(bool Succeeded, bool NotFound, string? Message);

/// <summary>
/// Manages seller product catalog, product images, custom subcategories, and measurement units.
/// </summary>
public class ProductService
{
    private readonly ApplicationDbContext _db;
    private readonly FileStorageService _fileStorage;

    public ProductService(ApplicationDbContext db, FileStorageService fileStorage)
    {
        _db = db;
        _fileStorage = fileStorage;
    }

    public Task<List<Product>> GetSellerProductsAsync(int sellerBusinessProfileId) =>
        _db.Products
            .Include(p => p.Category)
            .Include(p => p.MeasurementUnit)
            .Include(p => p.Images)
            .Where(p => p.SellerBusinessProfileId == sellerBusinessProfileId)
            .OrderByDescending(p => p.CreatedAtUtc)
            .ToListAsync();

    public Task<List<ProductCategory>> GetActiveCategoriesAsync() =>
        _db.ProductCategories
            .Include(c => c.ParentCategory)
            .Where(c => c.IsActive)
            .OrderBy(c => c.ParentCategory != null ? c.ParentCategory.DisplayOrder : c.DisplayOrder)
            .ThenBy(c => c.ParentCategoryId.HasValue)
            .ThenBy(c => c.Name)
            .ToListAsync();

    public Task<List<ProductCategory>> GetActiveParentCategoriesAsync() =>
        _db.ProductCategories
            .Where(c => c.IsActive && c.ParentCategoryId == null)
            .OrderBy(c => c.DisplayOrder)
            .ToListAsync();

    public Task<List<MeasurementUnit>> GetActiveUnitsAsync() =>
        _db.MeasurementUnits
            .Where(u => u.IsActive)
            .OrderBy(u => u.Name)
            .ToListAsync();

    public async Task<ProductActionResult> AddSubcategoryAsync(int parentCategoryId, string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            return new ProductActionResult(false, false, "Alt kategori adı zorunludur.");

        var parent = await _db.ProductCategories
            .FirstOrDefaultAsync(c => c.Id == parentCategoryId && c.ParentCategoryId == null && c.IsActive);
        if (parent is null)
            return new ProductActionResult(false, false, "Lütfen geçerli bir ana kategori seçiniz.");

        var cleanName = name.Trim();
        var cleanSlug = GenerateSlug(cleanName);
        var exists = await _db.ProductCategories.AnyAsync(c =>
            c.Slug == cleanSlug || c.Name.ToLower() == cleanName.ToLower());
        if (exists)
            return new ProductActionResult(false, false, $"'{cleanName}' kategorisi zaten mevcut.");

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
        return new ProductActionResult(true, false, $"'{cleanName}' alt kategorisi eklendi.");
    }

    public async Task<ProductActionResult> AddUnitAsync(string name, string symbol)
    {
        if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(symbol))
            return new ProductActionResult(false, false, "Birim adı ve sembolü zorunludur.");

        var cleanName = name.Trim();
        var cleanSymbol = symbol.Trim().ToLowerInvariant();
        var exists = await _db.MeasurementUnits.AnyAsync(u =>
            u.Symbol.ToLower() == cleanSymbol || u.Name.ToLower() == cleanName.ToLower());
        if (exists)
            return new ProductActionResult(false, false, $"'{cleanName} ({cleanSymbol})' birimi zaten mevcut.");

        _db.MeasurementUnits.Add(new MeasurementUnit
        {
            Name = cleanName,
            Symbol = cleanSymbol,
            IsActive = true
        });
        await _db.SaveChangesAsync();
        return new ProductActionResult(true, false, $"'{cleanName} ({cleanSymbol})' birimi eklendi.");
    }

    public async Task<ProductActionResult> CreateProductAsync(
        BusinessProfile biz,
        string name,
        int categoryId,
        int measurementUnitId,
        decimal referenceUnitPrice,
        string? brand,
        string? sku,
        string description,
        IFormFile? image)
    {
        if (biz.VerificationStatus != VerificationStatus.Approved || !biz.User.IsActive)
            return new ProductActionResult(false, false, "Ürün eklemek için işletme doğrulamanızın onaylanmış olması gerekir.");

        if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(description) || referenceUnitPrice <= 0)
            return new ProductActionResult(false, false, "Ürün adı, açıklaması ve pozitif referans fiyatı zorunludur.");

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
                return new ProductActionResult(false, false, saved.Error);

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
        return new ProductActionResult(true, false, "Ürün başarıyla eklendi ve yayınlandı.");
    }

    public async Task<ProductActionResult> UploadProductImageAsync(int sellerBusinessProfileId, int productId, IFormFile image)
    {
        var product = await _db.Products
            .Include(p => p.Images)
            .FirstOrDefaultAsync(p => p.Id == productId && p.SellerBusinessProfileId == sellerBusinessProfileId);

        if (product is null)
            return new ProductActionResult(false, true, null);

        if (product.Images.Count(i => i.IsActive) >= 5)
            return new ProductActionResult(false, false, "Bir ürün için en fazla 5 görsel yüklenebilir.");

        var saved = await _fileStorage.SaveProductImageAsync(image);
        if (!saved.Success)
            return new ProductActionResult(false, false, saved.Error);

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
        return new ProductActionResult(true, false, "Ürün görseli yüklendi.");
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
}
