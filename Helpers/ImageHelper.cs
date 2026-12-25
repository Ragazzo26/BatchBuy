using BatchBuy.Models;

namespace BatchBuy.Helpers;

public static class ImageHelper
{
    public const string DemoPrefix = "demo/";
    public const string BrandLogoUrl = "/images/general/batchbuy-logo.png";
    public const string BrandLogoWhiteUrl = "/images/general/batchbuy-logo-white.png";
    public const string FaviconUrl = "/images/general/batchbuy-favicon.png";

    public static string? GetProfilePhotoUrl(string? storedFileName)
    {
        if (string.IsNullOrWhiteSpace(storedFileName))
            return null;

        return $"/uploads/avatars/{Path.GetFileName(storedFileName)}";
    }

    public static string GetProductImageUrl(ProductImage? image)
    {
        if (image is null || string.IsNullOrWhiteSpace(image.StoredFileName))
            return string.Empty;

        if (image.StoredFileName.StartsWith(DemoPrefix, StringComparison.OrdinalIgnoreCase))
        {
            var fileName = Path.GetFileName(image.StoredFileName[DemoPrefix.Length..]);
            return $"/images/products/{fileName}";
        }

        return $"/uploads/products/{Path.GetFileName(image.StoredFileName)}";
    }

    public static string? GetPrimaryProductImageUrl(Product? product)
    {
        if (product?.Images is null || !product.Images.Any())
            return null;

        var primary = product.Images
            .Where(i => i.IsActive)
            .OrderByDescending(i => i.IsPrimary)
            .ThenBy(i => i.SortOrder)
            .FirstOrDefault();

        return primary is null ? null : GetProductImageUrl(primary);
    }

    public static string GetCategoryImageUrl(string? categorySlugOrName)
    {
        var key = BatchBuy.Controllers.SellerController.GenerateSlug(categorySlugOrName ?? string.Empty);
        return key switch
        {
            "gida" or "bakliyat-ve-kuru-gida" or "gida-ve-kuru-malzemeler" => "/images/categories/cat-gida-kuru.jpg",
            "un-ve-firincilik" or "firincilik-urunleri" => "/images/categories/cat-firincilik.jpg",
            "sut-ve-kahvaltilik" or "sut-ve-sut-urunleri" => "/images/categories/cat-sut-urunleri.jpg",
            "icecek" or "kahve-ve-cay" => "/images/categories/cat-kahve-cay.jpg",
            "su-ve-mesrubat" or "icecekler" => "/images/categories/cat-icecekler.svg",
            "ambalaj" or "bardak-ve-servis-kaplari" or "koli-ve-paketleme" or "ambalaj-urunleri" => "/images/categories/cat-ambalaj.jpg",
            "temizlik" or "temizlik-kimyasallari" or "kagit-ve-hijyen" => "/images/categories/cat-temizlik.jpg",
            "ofis-ve-kirtasiye" or "ofis-sarf-malzemeleri" or "kirtasiye" => "/images/categories/cat-ofis.jpg",
            "elektronik" or "is-yeri-cihazlari" or "sarf-ve-aksesuar" => "/images/categories/cat-elektronik.jpg",
            "diger" or "genel-ticari-urunler" => "/images/categories/cat-diger.jpg",
            _ => "/images/categories/cat-diger.jpg"
        };
    }

    public static string GetSupplierInitials(string? companyName)
    {
        if (string.IsNullOrWhiteSpace(companyName))
            return "BB";

        var parts = companyName.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 1)
            return parts[0][..Math.Min(2, parts[0].Length)].ToUpper(TurkeyTimeHelper.TurkishCulture);

        return $"{parts[0][0]}{parts[1][0]}".ToUpper(TurkeyTimeHelper.TurkishCulture);
    }
}
