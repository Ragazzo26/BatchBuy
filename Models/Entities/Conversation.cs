namespace BatchBuy.Models;

public class Conversation
{
    public int Id { get; set; }
    public string BuyerUserId { get; set; } = string.Empty;
    public ApplicationUser BuyerUser { get; set; } = null!;

    public int SellerBusinessProfileId { get; set; }
    public BusinessProfile SellerBusinessProfile { get; set; } = null!;

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;

    public ICollection<ChatMessage> Messages { get; set; } = new List<ChatMessage>();
}
