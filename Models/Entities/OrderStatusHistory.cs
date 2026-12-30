using System.ComponentModel.DataAnnotations;
using BatchBuy.Enums;

namespace BatchBuy.Models;

public class OrderStatusHistory
{
    [Key]
    public int Id { get; set; }
    public int CampaignOrderId { get; set; }
    public CampaignOrder CampaignOrder { get; set; } = null!;

    public OrderStatus? PreviousStatus { get; set; }
    public OrderStatus NewStatus { get; set; }
    [Required, StringLength(450)]
    public string ChangedByUserId { get; set; } = string.Empty;
    [Required, StringLength(40)]
    public string ActorRole { get; set; } = string.Empty;
    [StringLength(500)]
    public string? Note { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
