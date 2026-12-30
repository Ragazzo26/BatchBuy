using BatchBuy.Enums;
using BatchBuy.Models;

namespace BatchBuy.ViewModels;

public class AdminSellerSummaryViewModel
{
    public int BusinessProfileId { get; set; }
    public string UserId { get; set; } = string.Empty;
    public string CompanyName { get; set; } = string.Empty;
    public string BusinessType { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public bool UserIsActive { get; set; }
    public VerificationStatus VerificationStatus { get; set; }
    public int ProductCount { get; set; }
    public int ActiveCampaignCount { get; set; }
    public int TotalCampaignCount { get; set; }
    public int TotalStock { get; set; }
    public int SoldQuantity { get; set; }
    public decimal TotalRevenue { get; set; }
    public int PendingReleaseCount { get; set; }
    public int OpenDisputeCount { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}

public class AdminSellerDetailViewModel
{
    public BusinessProfile Business { get; set; } = null!;
    public string ActiveTab { get; set; } = "ozet";
    public bool IsDevelopment { get; set; }

    public int ActiveCampaignCount { get; set; }
    public int TotalSoldQuantity { get; set; }
    public decimal TotalRevenue { get; set; }
    public int PendingReleaseCount { get; set; }
    public int OpenDisputeCount { get; set; }

    public List<Product> Products { get; set; } = new();
    public List<Campaign> Campaigns { get; set; } = new();
    public List<CampaignOrder> Orders { get; set; } = new();
    public List<Payment> PendingPayments { get; set; } = new();
    public List<Dispute> Disputes { get; set; } = new();
    public List<AdminActionLog> AuditLogs { get; set; } = new();
}
