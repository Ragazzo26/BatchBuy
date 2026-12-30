namespace BatchBuy.Models;

public class DisputeAttachment
{
    public int Id { get; set; }
    public int DisputeId { get; set; }
    public Dispute Dispute { get; set; } = null!;

    public string UploadedByUserId { get; set; } = string.Empty;
    public string OriginalFileName { get; set; } = string.Empty;
    public string StoredFileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long FileSizeBytes { get; set; }
    public DateTime UploadedAtUtc { get; set; } = DateTime.UtcNow;
}
