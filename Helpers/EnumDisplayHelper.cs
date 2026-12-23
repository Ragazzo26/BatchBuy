using BatchBuy.Enums;

namespace BatchBuy.Helpers;

public static class EnumDisplayHelper
{
    public static string ToTurkishLabel(this VerificationStatus status) => status switch
    {
        VerificationStatus.Pending => "İnceleme Bekliyor",
        VerificationStatus.Approved => "Onaylandı",
        VerificationStatus.Rejected => "Reddedildi",
        VerificationStatus.MoreInformationRequired => "Ek Bilgi Gerekli",
        _ => status.ToString()
    };

    public static string ToTurkishLabel(this SellerApplicationStatus status) => status switch
    {
        SellerApplicationStatus.Pending => "İnceleme Bekliyor",
        SellerApplicationStatus.Approved => "Onaylandı",
        SellerApplicationStatus.Rejected => "Reddedildi",
        SellerApplicationStatus.MoreInformationRequired => "Ek Bilgi Gerekli",
        _ => status.ToString()
    };

    public static string ToTurkishLabel(this BuyerCapMode mode) => mode switch
    {
        BuyerCapMode.ByBusinessId => "İşletme Bazlı",
        BuyerCapMode.ByDeliveryAddress => "Teslimat Adresi Bazlı",
        _ => mode.ToString()
    };

    public static string ToTurkishLabel(this CampaignStatus status) => status switch
    {
        CampaignStatus.Draft => "Taslak",
        CampaignStatus.Scheduled => "Planlandı",
        CampaignStatus.Active => "Aktif",
        CampaignStatus.Closed => "Kapandı",
        CampaignStatus.Settled => "Sonuçlandı",
        CampaignStatus.Cancelled => "İptal Edildi",
        _ => status.ToString()
    };

    public static string ToTurkishLabel(this OrderStatus status) => status switch
    {
        OrderStatus.Reserved => "Rezerve Edildi",
        OrderStatus.AwaitingPayment => "Ödeme Bekleniyor",
        OrderStatus.Paid => "Ödeme Alındı",
        OrderStatus.Processing => "Hazırlanıyor",
        OrderStatus.Packed => "Paketlendi",
        OrderStatus.Shipped => "Kargoya Verildi",
        OrderStatus.Delivered => "Teslim Edildi",
        OrderStatus.Completed => "Tamamlandı",
        OrderStatus.Expired => "Süresi Doldu",
        OrderStatus.Cancelled => "İptal Edildi",
        OrderStatus.Disputed => "İtiraz Açıldı",
        _ => status.ToString()
    };

    public static string ToTurkishLabel(this PaymentStatus status) => status switch
    {
        PaymentStatus.Pending => "Beklemede",
        PaymentStatus.PaidAndHeld => "Yönetici Kontrolünde",
        PaymentStatus.ReleasePending => "Aktarım Bekliyor",
        PaymentStatus.ReleasedToSeller => "Satıcıya Aktarıldı",
        PaymentStatus.RefundPending => "İade Bekliyor",
        PaymentStatus.Refunded => "İade Edildi",
        PaymentStatus.Failed => "Başarısız",
        _ => status.ToString()
    };

    public static string ToTurkishLabel(this CashbackStatus status) => status switch
    {
        CashbackStatus.NotApplicable => "Uygulanmaz",
        CashbackStatus.Pending => "Beklemede",
        CashbackStatus.Completed => "Tamamlandı",
        CashbackStatus.Cancelled => "İptal Edildi",
        _ => status.ToString()
    };

    public static string ToTurkishLabel(this DisputeStatus status) => status switch
    {
        DisputeStatus.Open => "Açık",
        DisputeStatus.UnderReview => "İncelemede",
        DisputeStatus.ResolvedReleaseToSeller => "Satıcıya Aktarımla Çözüldü",
        DisputeStatus.ResolvedRefundToBuyer => "Tam İadeyle Çözüldü",
        DisputeStatus.ResolvedPartialRefund => "Kısmi İadeyle Çözüldü",
        _ => status.ToString()
    };

    public static string ToTurkishLabel(this NotificationType type) => type switch
    {
        NotificationType.Day2PaymentWindowStarted => "2. Gün Ödeme Penceresi Başladı",
        NotificationType.BookingExpired => "Rezervasyon Süresi Doldu",
        NotificationType.PaymentConfirmed => "Ödeme Onaylandı",
        NotificationType.CampaignSettled => "Kampanya Sonuçlandı",
        NotificationType.CampaignCancelled => "Kampanya İptal Edildi",
        NotificationType.CashbackIssued => "Cashback Tanımlandı",
        NotificationType.OrderShipped => "Sipariş Kargoya Verildi",
        NotificationType.DisputeUpdated => "İtiraz Güncellendi",
        NotificationType.VerificationUpdated => "Doğrulama Durumu Güncellendi",
        NotificationType.AdminAlert => "Yönetici Bildirimi",
        _ => type.ToString()
    };

    public static string ToTurkishLabel(this CampaignPhase phase) => phase switch
    {
        CampaignPhase.NotStarted => "Başlamadı",
        CampaignPhase.Day1 => "1. Gün (Rezervasyon veya Ödeme)",
        CampaignPhase.Day2 => "2. Gün (Mevcut Rezervasyon Ödeme)",
        CampaignPhase.Immediate => "Doğrudan Ödeme",
        CampaignPhase.FinalWindow => "Son Dakika Penceresi",
        CampaignPhase.Ended => "Sona Erdi",
        _ => phase.ToString()
    };

    public static string ToBadgeCssClass(this CampaignStatus status) => status switch
    {
        CampaignStatus.Draft => "bg-secondary",
        CampaignStatus.Scheduled => "bg-info text-dark",
        CampaignStatus.Active => "bg-success",
        CampaignStatus.Closed => "bg-warning text-dark",
        CampaignStatus.Settled => "bg-primary",
        CampaignStatus.Cancelled => "bg-danger",
        _ => "bg-secondary"
    };

    public static string ToBadgeCssClass(this OrderStatus status) => status switch
    {
        OrderStatus.Reserved => "bg-info text-dark",
        OrderStatus.AwaitingPayment => "bg-warning text-dark",
        OrderStatus.Paid => "bg-primary",
        OrderStatus.Processing => "bg-primary",
        OrderStatus.Packed => "bg-info text-dark",
        OrderStatus.Shipped => "bg-info text-dark",
        OrderStatus.Delivered => "bg-success",
        OrderStatus.Completed => "bg-success",
        OrderStatus.Expired => "bg-secondary",
        OrderStatus.Cancelled => "bg-danger",
        OrderStatus.Disputed => "bg-danger",
        _ => "bg-secondary"
    };

    public static string ToBadgeCssClass(this VerificationStatus status) => status switch
    {
        VerificationStatus.Pending => "bg-warning text-dark",
        VerificationStatus.Approved => "bg-success",
        VerificationStatus.Rejected => "bg-danger",
        VerificationStatus.MoreInformationRequired => "bg-info text-dark",
        _ => "bg-secondary"
    };

    public static string ToBadgeCssClass(this SellerApplicationStatus status) => status switch
    {
        SellerApplicationStatus.Pending => "bg-warning text-dark",
        SellerApplicationStatus.Approved => "bg-success",
        SellerApplicationStatus.Rejected => "bg-danger",
        SellerApplicationStatus.MoreInformationRequired => "bg-info text-dark",
        _ => "bg-secondary"
    };

    public static string ToBadgeCssClass(this PaymentStatus status) => status switch
    {
        PaymentStatus.Pending => "bg-secondary",
        PaymentStatus.PaidAndHeld => "bg-warning text-dark",
        PaymentStatus.ReleasePending => "bg-info text-dark",
        PaymentStatus.ReleasedToSeller => "bg-success",
        PaymentStatus.RefundPending => "bg-warning text-dark",
        PaymentStatus.Refunded => "bg-danger",
        PaymentStatus.Failed => "bg-danger",
        _ => "bg-secondary"
    };
}
