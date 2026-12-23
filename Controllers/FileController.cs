using BatchBuy.Data;
using BatchBuy.Models;
using BatchBuy.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BatchBuy.Controllers;

[Authorize]
public class FileController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly FileStorageService _fileStorage;

    public FileController(
        ApplicationDbContext db,
        UserManager<ApplicationUser> userManager,
        FileStorageService fileStorage)
    {
        _db = db;
        _userManager = userManager;
        _fileStorage = fileStorage;
    }

    [HttpGet]
    public async Task<IActionResult> VerificationDocument(int id)
    {
        var doc = await _db.VerificationDocuments
            .Include(d => d.BusinessProfile)
            .FirstOrDefaultAsync(d => d.Id == id);

        if (doc is null) return NotFound();

        var userId = _userManager.GetUserId(User);
        var isAdmin = User.IsInRole("Admin");
        var isOwner = doc.BusinessProfile.UserId == userId;

        if (!isAdmin && !isOwner)
            return Forbid();

        var path = _fileStorage.ResolveSafePrivatePath(doc.StoredFileName);
        if (path is null) return NotFound();

        return PhysicalFile(path, doc.ContentType, doc.OriginalFileName);
    }

    [HttpGet]
    public async Task<IActionResult> DisputeAttachment(int id)
    {
        var attachment = await _db.DisputeAttachments
            .Include(a => a.Dispute)
                .ThenInclude(d => d.CampaignOrder)
                    .ThenInclude(o => o.BusinessProfile)
            .Include(a => a.Dispute)
                .ThenInclude(d => d.CampaignOrder)
                    .ThenInclude(o => o.Campaign)
                        .ThenInclude(c => c.SellerBusinessProfile)
            .FirstOrDefaultAsync(a => a.Id == id);

        if (attachment is null) return NotFound();

        var userId = _userManager.GetUserId(User);
        var isAdmin = User.IsInRole("Admin");
        var isBuyer = attachment.Dispute.CampaignOrder.BusinessProfile.UserId == userId;
        var isSeller = attachment.Dispute.CampaignOrder.Campaign.SellerBusinessProfile.UserId == userId;

        if (!isAdmin && !isBuyer && !isSeller)
            return Forbid();

        var path = _fileStorage.ResolveSafePrivatePath(attachment.StoredFileName);
        if (path is null) return NotFound();

        return PhysicalFile(path, attachment.ContentType, attachment.OriginalFileName);
    }
}
