namespace BatchBuy.Enums;

public enum VerificationStatus
{
    Pending,
    Approved,
    Rejected,
    MoreInformationRequired
}

public enum SellerApplicationStatus
{
    Pending,
    Approved,
    Rejected,
    MoreInformationRequired
}

public enum BuyerCapMode
{
    ByBusinessId,
    ByDeliveryAddress
}

public enum CampaignStatus
{
    Draft,
    Scheduled,
    Active,
    Closed,
    Settled,
    Cancelled
}

public enum OrderStatus
{
    Reserved,
    AwaitingPayment,
    Paid,
    Processing,
    Packed,
    Shipped,
    Delivered,
    Completed,
    Expired,
    Cancelled,
    Disputed
}

public enum PaymentStatus
{
    Pending,
    PaidAndHeld,
    ReleasePending,
    ReleasedToSeller,
    RefundPending,
    Refunded,
    Failed
}

public enum CashbackStatus
{
    NotApplicable,
    Pending,
    Completed,
    Cancelled
}

public enum DisputeStatus
{
    Open,
    UnderReview,
    ResolvedReleaseToSeller,
    ResolvedRefundToBuyer,
    ResolvedPartialRefund
}

public enum NotificationType
{
    Day2PaymentWindowStarted,
    BookingExpired,
    PaymentConfirmed,
    CampaignSettled,
    CampaignCancelled,
    CashbackIssued,
    OrderShipped,
    DisputeUpdated,
    VerificationUpdated,
    AdminAlert
}

public enum CampaignPhase
{
    NotStarted,
    Day1,
    Day2,
    Immediate,
    FinalWindow,
    Ended
}

public enum OnboardingStatus
{
    NotStarted,
    InProgress,
    Completed
}
