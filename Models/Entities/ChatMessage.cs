namespace BatchBuy.Models;

public class ChatMessage
{
    public int Id { get; set; }
    public int ConversationId { get; set; }
    public Conversation Conversation { get; set; } = null!;

    public string SenderUserId { get; set; } = string.Empty;
    public ApplicationUser SenderUser { get; set; } = null!;

    public string Body { get; set; } = string.Empty;
    public bool IsRead { get; set; }
    public DateTime SentAtUtc { get; set; } = DateTime.UtcNow;
}
