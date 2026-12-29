using BatchBuy.Data;
using BatchBuy.Helpers;
using BatchBuy.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BatchBuy.Controllers;

[Authorize]
public class ChatController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;

    public ChatController(ApplicationDbContext db, UserManager<ApplicationUser> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    [HttpGet]
    public async Task<IActionResult> UnreadCount()
    {
        var uid = _userManager.GetUserId(User);
        if (string.IsNullOrEmpty(uid)) return Json(new { count = 0 });

        var sellerBizId = await _db.BusinessProfiles
            .AsNoTracking()
            .Where(b => b.UserId == uid)
            .Select(b => (int?)b.Id)
            .FirstOrDefaultAsync();

        var count = await _db.ChatMessages
            .AsNoTracking()
            .CountAsync(m =>
                !m.IsRead &&
                m.SenderUserId != uid &&
                (m.Conversation.BuyerUserId == uid ||
                 (sellerBizId.HasValue && m.Conversation.SellerBusinessProfileId == sellerBizId.Value)));

        return Json(new { count });
    }

    [HttpGet]
    public async Task<IActionResult> Conversations()
    {
        var uid = _userManager.GetUserId(User);
        if (string.IsNullOrEmpty(uid)) return Challenge();

        var sellerBizId = await _db.BusinessProfiles
            .AsNoTracking()
            .Where(b => b.UserId == uid)
            .Select(b => (int?)b.Id)
            .FirstOrDefaultAsync();

        var list = await _db.Conversations
            .AsNoTracking()
            .Include(c => c.BuyerUser).ThenInclude(u => u.BusinessProfile)
            .Include(c => c.SellerBusinessProfile)
            .Include(c => c.Messages)
            .Where(c => c.BuyerUserId == uid || (sellerBizId.HasValue && c.SellerBusinessProfileId == sellerBizId.Value))
            .OrderByDescending(c => c.UpdatedAtUtc)
            .Take(50)
            .ToListAsync();

        var items = list.Select(c =>
        {
            bool isBuyerSide = c.BuyerUserId == uid;
            var last = c.Messages.OrderByDescending(m => m.SentAtUtc).FirstOrDefault();
            var unread = c.Messages.Count(m => !m.IsRead && m.SenderUserId != uid);
            var counterpartName = isBuyerSide
                ? c.SellerBusinessProfile.CompanyName
                : (c.BuyerUser.BusinessProfile?.CompanyName ?? c.BuyerUser.FullName);

            return new
            {
                id = c.Id,
                name = counterpartName,
                roleLabel = isBuyerSide ? "Satıcı" : "Alıcı",
                lastMessage = last?.Body ?? "",
                lastAt = last is not null ? TurkeyTimeHelper.FormatIstanbulDateTime(last.SentAtUtc) : "",
                unread
            };
        });

        return Json(items);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Open(int sellerBusinessProfileId)
    {
        var uid = _userManager.GetUserId(User);
        if (string.IsNullOrEmpty(uid)) return Challenge();

        var seller = await _db.BusinessProfiles
            .AsNoTracking()
            .FirstOrDefaultAsync(b => b.Id == sellerBusinessProfileId);

        if (seller is null)
            return NotFound(new { error = "Satıcı bulunamadı." });

        if (seller.UserId == uid)
            return BadRequest(new { error = "Kendinize mesaj gönderemezsiniz." });

        var conv = await _db.Conversations
            .FirstOrDefaultAsync(c => c.BuyerUserId == uid && c.SellerBusinessProfileId == sellerBusinessProfileId);

        if (conv is null)
        {
            conv = new Conversation
            {
                BuyerUserId = uid,
                SellerBusinessProfileId = sellerBusinessProfileId,
                CreatedAtUtc = DateTime.UtcNow,
                UpdatedAtUtc = DateTime.UtcNow
            };
            _db.Conversations.Add(conv);
            await _db.SaveChangesAsync();
        }

        return Json(new
        {
            id = conv.Id,
            name = seller.CompanyName,
            roleLabel = "Satıcı"
        });
    }

    [HttpGet]
    public async Task<IActionResult> Messages(int conversationId)
    {
        var uid = _userManager.GetUserId(User);
        if (string.IsNullOrEmpty(uid)) return Challenge();

        var sellerBizId = await _db.BusinessProfiles
            .AsNoTracking()
            .Where(b => b.UserId == uid)
            .Select(b => (int?)b.Id)
            .FirstOrDefaultAsync();

        var conv = await _db.Conversations
            .Include(c => c.BuyerUser).ThenInclude(u => u.BusinessProfile)
            .Include(c => c.SellerBusinessProfile)
            .FirstOrDefaultAsync(c => c.Id == conversationId);

        if (conv is null) return NotFound();

        bool allowed = conv.BuyerUserId == uid || (sellerBizId.HasValue && conv.SellerBusinessProfileId == sellerBizId.Value);
        if (!allowed) return Forbid();

        var msgs = await _db.ChatMessages
            .Where(m => m.ConversationId == conversationId)
            .OrderBy(m => m.SentAtUtc)
            .ToListAsync();

        bool markedAny = false;
        foreach (var m in msgs.Where(x => !x.IsRead && x.SenderUserId != uid))
        {
            m.IsRead = true;
            markedAny = true;
        }
        if (markedAny) await _db.SaveChangesAsync();

        var counterpartName = conv.BuyerUserId == uid
            ? conv.SellerBusinessProfile.CompanyName
            : (conv.BuyerUser.BusinessProfile?.CompanyName ?? conv.BuyerUser.FullName);

        return Json(new
        {
            conversationId = conv.Id,
            name = counterpartName,
            messages = msgs.Select(m => new
            {
                id = m.Id,
                body = m.Body,
                isMine = m.SenderUserId == uid,
                sentAt = TurkeyTimeHelper.FormatIstanbulDateTime(m.SentAtUtc)
            })
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Send(int conversationId, string body)
    {
        var uid = _userManager.GetUserId(User);
        if (string.IsNullOrEmpty(uid)) return Challenge();

        var cleanBody = body?.Trim();
        if (string.IsNullOrWhiteSpace(cleanBody))
            return BadRequest(new { error = "Mesaj boş olamaz." });

        if (cleanBody.Length > 1500)
            cleanBody = cleanBody[..1500];

        var sellerBizId = await _db.BusinessProfiles
            .AsNoTracking()
            .Where(b => b.UserId == uid)
            .Select(b => (int?)b.Id)
            .FirstOrDefaultAsync();

        var conv = await _db.Conversations.FirstOrDefaultAsync(c => c.Id == conversationId);
        if (conv is null) return NotFound();

        bool allowed = conv.BuyerUserId == uid || (sellerBizId.HasValue && conv.SellerBusinessProfileId == sellerBizId.Value);
        if (!allowed) return Forbid();

        var now = DateTime.UtcNow;
        var msg = new ChatMessage
        {
            ConversationId = conversationId,
            SenderUserId = uid,
            Body = cleanBody,
            IsRead = false,
            SentAtUtc = now
        };
        _db.ChatMessages.Add(msg);
        conv.UpdatedAtUtc = now;
        await _db.SaveChangesAsync();

        return Json(new
        {
            id = msg.Id,
            body = msg.Body,
            isMine = true,
            sentAt = TurkeyTimeHelper.FormatIstanbulDateTime(msg.SentAtUtc)
        });
    }
}
