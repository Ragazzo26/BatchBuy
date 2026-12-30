namespace BatchBuy.Models;

public class DisputeResponse
{
    public int Id { get; set; }
    public int DisputeId { get; set; }
    public Dispute Dispute { get; set; } = null!;

    public string RespondedByUserId { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
