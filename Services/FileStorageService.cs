namespace BatchBuy.Services;

public class FileStorageService
{
    public const long MaxProductImageBytes = 5 * 1024 * 1024; // 5 MB
    public const long MaxProfilePhotoBytes = 2 * 1024 * 1024; // 2 MB
    public const long MaxPrivateDocumentBytes = 10 * 1024 * 1024; // 10 MB

    private static readonly HashSet<string> AllowedImageExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".webp"
    };

    private static readonly HashSet<string> AllowedImageContentTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "image/jpeg", "image/png", "image/webp"
    };

    private static readonly HashSet<string> AllowedDocExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".pdf", ".jpg", ".jpeg", ".png"
    };

    private static readonly HashSet<string> AllowedDocContentTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "application/pdf", "image/jpeg", "image/png"
    };

    private readonly IWebHostEnvironment _env;

    public FileStorageService(IWebHostEnvironment env)
    {
        _env = env;
    }

    public string ProductUploadsRoot => Path.Combine(_env.WebRootPath, "uploads", "products");
    // Profile photos are public marketplace avatars with unguessable GUID filenames and strict validation.
    // Private verification and dispute documents remain outside wwwroot in App_Data.
    public string AvatarUploadsRoot => Path.Combine(_env.WebRootPath, "uploads", "avatars");
    public string PrivateDocumentsRoot => Path.Combine(_env.ContentRootPath, "App_Data", "uploads", "documents");

    public async Task<(bool Success, string? Error, string? StoredFileName)> SaveProfilePhotoAsync(IFormFile file)
    {
        if (file is null || file.Length == 0)
            return (false, "Lütfen geçerli bir profil fotoğrafı seçiniz.", null);

        if (file.Length > MaxProfilePhotoBytes)
            return (false, "Profil fotoğrafı en fazla 2 MB olabilir.", null);

        var ext = Path.GetExtension(file.FileName);
        if (string.IsNullOrEmpty(ext) || !AllowedImageExtensions.Contains(ext))
            return (false, "Sadece JPG, JPEG, PNG veya WEBP formatında fotoğraf yükleyebilirsiniz.", null);

        if (!AllowedImageContentTypes.Contains(file.ContentType))
            return (false, "Geçersiz görsel içerik türü.", null);

        byte[] header = new byte[12];
        using (var stream = file.OpenReadStream())
        {
            var read = await stream.ReadAsync(header.AsMemory(0, header.Length));
            if (!HasValidSignature(ext, header, read))
                return (false, "Dosya içeriği uzantısı ile eşleşmiyor (geçersiz görsel imzası).", null);
        }

        Directory.CreateDirectory(AvatarUploadsRoot);
        var safeExt = ext.ToLowerInvariant() == ".jpeg" ? ".jpg" : ext.ToLowerInvariant();
        var storedName = $"{Guid.NewGuid():N}{safeExt}";
        var fullPath = Path.Combine(AvatarUploadsRoot, storedName);

        using (var fs = new FileStream(fullPath, FileMode.CreateNew, FileAccess.Write))
        {
            await file.CopyToAsync(fs);
        }

        return (true, null, storedName);
    }

    public void DeleteProfilePhoto(string? storedFileName)
    {
        if (string.IsNullOrWhiteSpace(storedFileName))
            return;

        var fileNameOnly = Path.GetFileName(storedFileName);
        if (fileNameOnly != storedFileName || storedFileName.Contains("..", StringComparison.Ordinal))
            return;

        var rootFull = Path.GetFullPath(AvatarUploadsRoot);
        var candidate = Path.GetFullPath(Path.Combine(rootFull, fileNameOnly));
        if (candidate.StartsWith(rootFull + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) && File.Exists(candidate))
        {
            File.Delete(candidate);
        }
    }

    public async Task<(bool Success, string? Error, string? StoredFileName, string? ContentType, long FileSize)> SaveProductImageAsync(IFormFile file)
    {
        if (file is null || file.Length == 0)
            return (false, "Lütfen geçerli bir görsel dosyası seçiniz.", null, null, 0);

        if (file.Length > MaxProductImageBytes)
            return (false, "Ürün görseli en fazla 5 MB olabilir.", null, null, 0);

        var ext = Path.GetExtension(file.FileName);
        if (string.IsNullOrEmpty(ext) || !AllowedImageExtensions.Contains(ext))
            return (false, "Sadece JPG, JPEG, PNG veya WEBP formatında görsel yükleyebilirsiniz.", null, null, 0);

        if (!AllowedImageContentTypes.Contains(file.ContentType))
            return (false, "Geçersiz dosya içerik türü.", null, null, 0);

        byte[] header = new byte[12];
        using (var stream = file.OpenReadStream())
        {
            var read = await stream.ReadAsync(header.AsMemory(0, header.Length));
            if (!HasValidSignature(ext, header, read))
                return (false, "Dosya içeriği uzantısı ile eşleşmiyor (geçersiz görsel imzası).", null, null, 0);
        }

        Directory.CreateDirectory(ProductUploadsRoot);
        var safeExt = ext.ToLowerInvariant() == ".jpeg" ? ".jpg" : ext.ToLowerInvariant();
        var storedName = $"{Guid.NewGuid():N}{safeExt}";
        var fullPath = Path.Combine(ProductUploadsRoot, storedName);

        using (var fs = new FileStream(fullPath, FileMode.CreateNew, FileAccess.Write))
        {
            await file.CopyToAsync(fs);
        }

        return (true, null, storedName, file.ContentType, file.Length);
    }

    public async Task<(bool Success, string? Error, string? StoredFileName, string? ContentType, long FileSize)> SavePrivateDocumentAsync(IFormFile file)
    {
        if (file is null || file.Length == 0)
            return (false, "Lütfen geçerli bir belge dosyası seçiniz.", null, null, 0);

        if (file.Length > MaxPrivateDocumentBytes)
            return (false, "Belge dosyası en fazla 10 MB olabilir.", null, null, 0);

        var ext = Path.GetExtension(file.FileName);
        if (string.IsNullOrEmpty(ext) || !AllowedDocExtensions.Contains(ext))
            return (false, "Sadece PDF, JPG veya PNG formatında belge yükleyebilirsiniz.", null, null, 0);

        if (!AllowedDocContentTypes.Contains(file.ContentType))
            return (false, "Geçersiz belge içerik türü.", null, null, 0);

        byte[] header = new byte[12];
        using (var stream = file.OpenReadStream())
        {
            var read = await stream.ReadAsync(header.AsMemory(0, header.Length));
            if (!HasValidSignature(ext, header, read))
                return (false, "Dosya içeriği uzantısı ile eşleşmiyor (geçersiz dosya imzası).", null, null, 0);
        }

        Directory.CreateDirectory(PrivateDocumentsRoot);
        var safeExt = ext.ToLowerInvariant() == ".jpeg" ? ".jpg" : ext.ToLowerInvariant();
        var storedName = $"{Guid.NewGuid():N}{safeExt}";
        var fullPath = Path.Combine(PrivateDocumentsRoot, storedName);

        using (var fs = new FileStream(fullPath, FileMode.CreateNew, FileAccess.Write))
        {
            await file.CopyToAsync(fs);
        }

        return (true, null, storedName, file.ContentType, file.Length);
    }

    public string? ResolveSafePrivatePath(string storedFileName)
    {
        if (string.IsNullOrWhiteSpace(storedFileName))
            return null;

        var fileNameOnly = Path.GetFileName(storedFileName);
        if (fileNameOnly != storedFileName || storedFileName.Contains("..", StringComparison.Ordinal))
            return null;

        var rootFull = Path.GetFullPath(PrivateDocumentsRoot);
        var candidate = Path.GetFullPath(Path.Combine(rootFull, fileNameOnly));
        if (!candidate.StartsWith(rootFull + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            return null;

        return File.Exists(candidate) ? candidate : null;
    }

    public static bool HasValidSignature(string extension, ReadOnlySpan<byte> header, int bytesRead)
    {
        var ext = extension.ToLowerInvariant();
        if (ext is ".jpg" or ".jpeg")
            return bytesRead >= 3 && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF;

        if (ext == ".png")
            return bytesRead >= 8 &&
                   header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47 &&
                   header[4] == 0x0D && header[5] == 0x0A && header[6] == 0x1A && header[7] == 0x0A;

        if (ext == ".pdf")
            return bytesRead >= 4 &&
                   header[0] == 0x25 && header[1] == 0x50 && header[2] == 0x44 && header[3] == 0x46;

        if (ext == ".webp")
            return bytesRead >= 12 &&
                   header[0] == 0x52 && header[1] == 0x49 && header[2] == 0x46 && header[3] == 0x46 &&
                   header[8] == 0x57 && header[9] == 0x45 && header[10] == 0x42 && header[11] == 0x50;

        return false;
    }
}
