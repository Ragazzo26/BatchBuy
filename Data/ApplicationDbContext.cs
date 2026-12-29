using BatchBuy.Enums;
using BatchBuy.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace BatchBuy.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<BusinessProfile> BusinessProfiles => Set<BusinessProfile>();
    public DbSet<BusinessAddress> BusinessAddresses => Set<BusinessAddress>();
    public DbSet<VerificationDocument> VerificationDocuments => Set<VerificationDocument>();
    public DbSet<SellerApplication> SellerApplications => Set<SellerApplication>();
    public DbSet<ProductCategory> ProductCategories => Set<ProductCategory>();
    public DbSet<MeasurementUnit> MeasurementUnits => Set<MeasurementUnit>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<ProductImage> ProductImages => Set<ProductImage>();
    public DbSet<Campaign> Campaigns => Set<Campaign>();
    public DbSet<CampaignDiscountTier> CampaignDiscountTiers => Set<CampaignDiscountTier>();
    public DbSet<CampaignOrder> CampaignOrders => Set<CampaignOrder>();
    public DbSet<OrderStatusHistory> OrderStatusHistories => Set<OrderStatusHistory>();
    public DbSet<CartItem> CartItems => Set<CartItem>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<CashbackTransaction> CashbackTransactions => Set<CashbackTransaction>();
    public DbSet<RefundTransaction> RefundTransactions => Set<RefundTransaction>();
    public DbSet<Shipment> Shipments => Set<Shipment>();
    public DbSet<Invoice> Invoices => Set<Invoice>();
    public DbSet<Dispute> Disputes => Set<Dispute>();
    public DbSet<DisputeResponse> DisputeResponses => Set<DisputeResponse>();
    public DbSet<DisputeAttachment> DisputeAttachments => Set<DisputeAttachment>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<CorporateInquiry> CorporateInquiries => Set<CorporateInquiry>();
    public DbSet<AdminActionLog> AdminActionLogs => Set<AdminActionLog>();
    public DbSet<Conversation> Conversations => Set<Conversation>();
    public DbSet<ChatMessage> ChatMessages => Set<ChatMessage>();
    public DbSet<StoreFollow> StoreFollows => Set<StoreFollow>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // ApplicationUser
        builder.Entity<ApplicationUser>(e =>
        {
            e.Property(x => x.FullName).HasMaxLength(150).IsRequired();
            e.Property(x => x.FirstName).HasMaxLength(75);
            e.Property(x => x.LastName).HasMaxLength(75);
            e.Property(x => x.ProfilePhotoFileName).HasMaxLength(255);
            e.Property(x => x.RegistrationIntent).HasMaxLength(20);
            e.Property(x => x.OnboardingStatus).HasConversion<string>().HasMaxLength(30).HasDefaultValue(OnboardingStatus.NotStarted);
            e.Property(x => x.SuspensionReason).HasMaxLength(500);
        });

        // BusinessProfile
        builder.Entity<BusinessProfile>(e =>
        {
            e.HasIndex(x => x.UserId).IsUnique();
            e.Property(x => x.CompanyName).HasMaxLength(200).IsRequired();
            e.Property(x => x.BusinessType).HasMaxLength(100).IsRequired();
            e.Property(x => x.ContactPersonName).HasMaxLength(150).IsRequired();
            e.Property(x => x.BusinessEmail).HasMaxLength(200).IsRequired();
            e.Property(x => x.BusinessPhone).HasMaxLength(30).IsRequired();
            e.Property(x => x.MainAddress).HasMaxLength(500).IsRequired();
            e.Property(x => x.TaxNumber).HasMaxLength(11);
            e.Property(x => x.IntendedProductGroups).HasMaxLength(500);
            e.Property(x => x.VerificationStatus).HasConversion<string>().HasMaxLength(40);
            e.Property(x => x.VerificationReviewNote).HasMaxLength(1000);

            e.HasOne(x => x.User)
                .WithOne(u => u.BusinessProfile)
                .HasForeignKey<BusinessProfile>(x => x.UserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // BusinessAddress
        builder.Entity<BusinessAddress>(e =>
        {
            e.Property(x => x.Title).HasMaxLength(100).IsRequired();
            e.Property(x => x.RecipientName).HasMaxLength(150);
            e.Property(x => x.RecipientPhone).HasMaxLength(30);
            e.Property(x => x.City).HasMaxLength(100).IsRequired();
            e.Property(x => x.District).HasMaxLength(100).IsRequired();
            e.Property(x => x.Neighborhood).HasMaxLength(120);
            e.Property(x => x.StreetLine).HasMaxLength(300).IsRequired();
            e.Property(x => x.BuildingNumber).HasMaxLength(40);
            e.Property(x => x.ApartmentOrOfficeNo).HasMaxLength(40);
            e.Property(x => x.PostalCode).HasMaxLength(20).IsRequired();
            e.Property(x => x.FullAddress).HasMaxLength(500);
            e.Property(x => x.Directions).HasMaxLength(300);
            e.Property(x => x.NormalizedKey).HasMaxLength(600).IsRequired();
            e.HasIndex(x => new { x.BusinessProfileId, x.NormalizedKey });

            e.HasOne(x => x.BusinessProfile)
                .WithMany(b => b.Addresses)
                .HasForeignKey(x => x.BusinessProfileId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // VerificationDocument
        builder.Entity<VerificationDocument>(e =>
        {
            e.Property(x => x.OriginalFileName).HasMaxLength(255).IsRequired();
            e.Property(x => x.StoredFileName).HasMaxLength(255).IsRequired();
            e.Property(x => x.ContentType).HasMaxLength(100).IsRequired();
            e.Property(x => x.Description).HasMaxLength(300);

            e.HasOne(x => x.BusinessProfile)
                .WithMany(b => b.VerificationDocuments)
                .HasForeignKey(x => x.BusinessProfileId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // SellerApplication
        builder.Entity<SellerApplication>(e =>
        {
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(40);
            e.Property(x => x.ApplicationNote).HasMaxLength(1000);
            e.Property(x => x.ReviewNote).HasMaxLength(1000);

            e.HasOne(x => x.BusinessProfile)
                .WithMany(b => b.SellerApplications)
                .HasForeignKey(x => x.BusinessProfileId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // ProductCategory
        builder.Entity<ProductCategory>(e =>
        {
            e.HasIndex(x => x.Slug).IsUnique();
            e.Property(x => x.Name).HasMaxLength(120).IsRequired();
            e.Property(x => x.Slug).HasMaxLength(140).IsRequired();
            e.Property(x => x.Description).HasMaxLength(400);
            e.Property(x => x.IconClass).HasMaxLength(60).IsRequired();

            e.HasOne(x => x.ParentCategory)
                .WithMany(p => p.SubCategories)
                .HasForeignKey(x => x.ParentCategoryId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // MeasurementUnit
        builder.Entity<MeasurementUnit>(e =>
        {
            e.HasIndex(x => x.Symbol).IsUnique();
            e.Property(x => x.Name).HasMaxLength(60).IsRequired();
            e.Property(x => x.Symbol).HasMaxLength(20).IsRequired();
        });

        // Product
        builder.Entity<Product>(e =>
        {
            e.Property(x => x.Name).HasMaxLength(200).IsRequired();
            e.Property(x => x.Brand).HasMaxLength(100);
            e.Property(x => x.Sku).HasMaxLength(80);
            e.Property(x => x.Description).HasMaxLength(2000).IsRequired();
            e.Property(x => x.ReferenceUnitPrice).HasPrecision(18, 2);
            e.Property(x => x.DeactivationReason).HasMaxLength(500);

            e.HasOne(x => x.SellerBusinessProfile)
                .WithMany(b => b.Products)
                .HasForeignKey(x => x.SellerBusinessProfileId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(x => x.Category)
                .WithMany(c => c.Products)
                .HasForeignKey(x => x.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(x => x.MeasurementUnit)
                .WithMany(u => u.Products)
                .HasForeignKey(x => x.MeasurementUnitId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // ProductImage
        builder.Entity<ProductImage>(e =>
        {
            e.Property(x => x.StoredFileName).HasMaxLength(255).IsRequired();
            e.Property(x => x.OriginalFileName).HasMaxLength(255).IsRequired();
            e.Property(x => x.ContentType).HasMaxLength(100).IsRequired();

            e.HasOne(x => x.Product)
                .WithMany(p => p.Images)
                .HasForeignKey(x => x.ProductId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // Campaign
        builder.Entity<Campaign>(e =>
        {
            e.Property(x => x.Title).HasMaxLength(200).IsRequired();
            e.Property(x => x.Description).HasMaxLength(3000).IsRequired();
            e.Property(x => x.CampaignUnitPrice).HasPrecision(18, 2);
            e.Property(x => x.BaseDiscount).HasPrecision(5, 2);
            e.Property(x => x.FinalDiscountPercentage).HasPrecision(5, 2);
            e.Property(x => x.BuyerCapMode).HasConversion<string>().HasMaxLength(30);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(30);
            e.Property(x => x.CancellationReason).HasMaxLength(1000);
            e.Property(x => x.RowVersion).IsRowVersion();

            e.Ignore(x => x.Day2StartUtc);
            e.Ignore(x => x.BookingExpiryUtc);
            e.Ignore(x => x.EndTimeUtc);
            e.Ignore(x => x.FinalWindowStartUtc);
            e.Ignore(x => x.StockRemaining);

            e.HasIndex(x => new { x.Status, x.StartTimeUtc });

            e.HasOne(x => x.SellerBusinessProfile)
                .WithMany(b => b.Campaigns)
                .HasForeignKey(x => x.SellerBusinessProfileId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(x => x.Product)
                .WithMany(p => p.Campaigns)
                .HasForeignKey(x => x.ProductId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(x => x.MeasurementUnit)
                .WithMany(u => u.Campaigns)
                .HasForeignKey(x => x.MeasurementUnitId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // CampaignDiscountTier
        builder.Entity<CampaignDiscountTier>(e =>
        {
            e.HasIndex(x => new { x.CampaignId, x.RequiredVolume }).IsUnique();
            e.Property(x => x.DiscountPercentage).HasPrecision(5, 2);

            e.HasOne(x => x.Campaign)
                .WithMany(c => c.DiscountTiers)
                .HasForeignKey(x => x.CampaignId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // CampaignOrder (critical filtered unique index!)
        builder.Entity<CampaignOrder>(e =>
        {
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(30);
            e.Property(x => x.UnitPriceSnapshot).HasPrecision(18, 2);
            e.Property(x => x.BaseDiscountSnapshot).HasPrecision(5, 2);
            e.Property(x => x.InitialAmountExpected).HasPrecision(18, 2);
            e.Property(x => x.InitialAmountPaid).HasPrecision(18, 2);
            e.Property(x => x.FinalDiscountPercentage).HasPrecision(5, 2);
            e.Property(x => x.AmountAtFinalDiscount).HasPrecision(18, 2);
            e.Property(x => x.DeliveryAddressSnapshot).HasMaxLength(600).IsRequired();
            e.Property(x => x.NormalizedDeliveryAddressKey).HasMaxLength(600).IsRequired();
            e.Property(x => x.CancellationReason).HasMaxLength(1000);
            e.Property(x => x.RowVersion).IsRowVersion();

            // Non-unique index to allow repeat purchases of the same campaign by the same business
            e.HasIndex(x => new { x.BusinessProfileId, x.CampaignId });

            e.HasOne(x => x.Campaign)
                .WithMany(c => c.Orders)
                .HasForeignKey(x => x.CampaignId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(x => x.BusinessProfile)
                .WithMany(b => b.Orders)
                .HasForeignKey(x => x.BusinessProfileId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(x => x.DeliveryAddress)
                .WithMany()
                .HasForeignKey(x => x.DeliveryAddressId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // OrderStatusHistory
        builder.Entity<OrderStatusHistory>(e =>
        {
            e.Property(x => x.PreviousStatus).HasConversion<string>().HasMaxLength(30);
            e.Property(x => x.NewStatus).HasConversion<string>().HasMaxLength(30);
            e.Property(x => x.ChangedByUserId).HasMaxLength(450).IsRequired();
            e.Property(x => x.ActorRole).HasMaxLength(40).IsRequired();
            e.Property(x => x.Note).HasMaxLength(500);
            e.HasIndex(x => new { x.CampaignOrderId, x.CreatedAtUtc });

            e.HasOne(x => x.CampaignOrder)
                .WithMany(o => o.StatusHistory)
                .HasForeignKey(x => x.CampaignOrderId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // CartItem
        builder.Entity<CartItem>(e =>
        {
            e.HasIndex(x => new { x.BusinessProfileId, x.CampaignId }).IsUnique();

            e.HasOne(x => x.BusinessProfile)
                .WithMany(b => b.CartItems)
                .HasForeignKey(x => x.BusinessProfileId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(x => x.Campaign)
                .WithMany(c => c.CartItems)
                .HasForeignKey(x => x.CampaignId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(x => x.DeliveryAddress)
                .WithMany()
                .HasForeignKey(x => x.DeliveryAddressId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // Payment
        builder.Entity<Payment>(e =>
        {
            e.Property(x => x.Amount).HasPrecision(18, 2);
            e.Property(x => x.ReleasedAmount).HasPrecision(18, 2);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(30);
            e.Property(x => x.SimulationReference).HasMaxLength(80).IsRequired();
            e.Property(x => x.FailureReason).HasMaxLength(500);
            e.Property(x => x.RowVersion).IsRowVersion();

            e.HasOne(x => x.CampaignOrder)
                .WithMany(o => o.Payments)
                .HasForeignKey(x => x.CampaignOrderId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // CashbackTransaction (at most one per order)
        builder.Entity<CashbackTransaction>(e =>
        {
            e.HasIndex(x => x.CampaignOrderId).IsUnique();
            e.Property(x => x.Amount).HasPrecision(18, 2);
            e.Property(x => x.AppliedFinalDiscount).HasPrecision(5, 2);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(30);
            e.Property(x => x.Note).HasMaxLength(500);

            e.HasOne(x => x.CampaignOrder)
                .WithOne(o => o.CashbackTransaction)
                .HasForeignKey<CashbackTransaction>(x => x.CampaignOrderId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // RefundTransaction
        builder.Entity<RefundTransaction>(e =>
        {
            e.Property(x => x.Amount).HasPrecision(18, 2);
            e.Property(x => x.Reason).HasMaxLength(1000).IsRequired();
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(30);

            e.HasOne(x => x.CampaignOrder)
                .WithMany(o => o.RefundTransactions)
                .HasForeignKey(x => x.CampaignOrderId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // Shipment
        builder.Entity<Shipment>(e =>
        {
            e.HasIndex(x => x.CampaignOrderId).IsUnique();
            e.Property(x => x.CarrierName).HasMaxLength(120).IsRequired();
            e.Property(x => x.TrackingNumber).HasMaxLength(120).IsRequired();
            e.Property(x => x.Notes).HasMaxLength(500);

            e.HasOne(x => x.CampaignOrder)
                .WithOne(o => o.Shipment)
                .HasForeignKey<Shipment>(x => x.CampaignOrderId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // Invoice (immutable snapshot per paid order)
        builder.Entity<Invoice>(e =>
        {
            e.HasIndex(x => x.InvoiceNumber).IsUnique();
            e.HasIndex(x => x.CampaignOrderId).IsUnique();
            e.Property(x => x.InvoiceNumber).HasMaxLength(40).IsRequired();
            e.Property(x => x.BuyerCompanyName).HasMaxLength(200).IsRequired();
            e.Property(x => x.BuyerEmail).HasMaxLength(200).IsRequired();
            e.Property(x => x.BuyerPhone).HasMaxLength(40).IsRequired();
            e.Property(x => x.DeliveryAddressSnapshot).HasMaxLength(600).IsRequired();
            e.Property(x => x.SellerCompanyName).HasMaxLength(200).IsRequired();
            e.Property(x => x.SellerEmail).HasMaxLength(200).IsRequired();
            e.Property(x => x.SellerPhone).HasMaxLength(40).IsRequired();
            e.Property(x => x.CampaignTitle).HasMaxLength(200).IsRequired();
            e.Property(x => x.ProductName).HasMaxLength(200).IsRequired();
            e.Property(x => x.ProductImageUrl).HasMaxLength(400);
            e.Property(x => x.UnitSymbol).HasMaxLength(20).IsRequired();
            e.Property(x => x.OriginalUnitPrice).HasPrecision(18, 2);
            e.Property(x => x.AppliedDiscountPercentage).HasPrecision(5, 2);
            e.Property(x => x.FinalUnitPrice).HasPrecision(18, 2);
            e.Property(x => x.Subtotal).HasPrecision(18, 2);
            e.Property(x => x.TotalAmount).HasPrecision(18, 2);
            e.Property(x => x.PaymentStatusSnapshot).HasMaxLength(60).IsRequired();
            e.Property(x => x.OrderStatusSnapshot).HasMaxLength(60).IsRequired();

            e.HasOne(x => x.CampaignOrder)
                .WithOne(o => o.Invoice)
                .HasForeignKey<Invoice>(x => x.CampaignOrderId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // Dispute
        builder.Entity<Dispute>(e =>
        {
            e.HasIndex(x => x.CampaignOrderId).IsUnique();
            e.Property(x => x.Reason).HasMaxLength(200).IsRequired();
            e.Property(x => x.Description).HasMaxLength(2000).IsRequired();
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(40);
            e.Property(x => x.ResolutionNote).HasMaxLength(1000);
            e.Property(x => x.RefundAmount).HasPrecision(18, 2);

            e.HasOne(x => x.CampaignOrder)
                .WithOne(o => o.Dispute)
                .HasForeignKey<Dispute>(x => x.CampaignOrderId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // DisputeResponse
        builder.Entity<DisputeResponse>(e =>
        {
            e.HasIndex(x => x.DisputeId).IsUnique();
            e.Property(x => x.Message).HasMaxLength(2000).IsRequired();

            e.HasOne(x => x.Dispute)
                .WithOne(d => d.SellerResponse)
                .HasForeignKey<DisputeResponse>(x => x.DisputeId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // DisputeAttachment
        builder.Entity<DisputeAttachment>(e =>
        {
            e.Property(x => x.OriginalFileName).HasMaxLength(255).IsRequired();
            e.Property(x => x.StoredFileName).HasMaxLength(255).IsRequired();
            e.Property(x => x.ContentType).HasMaxLength(100).IsRequired();

            e.HasOne(x => x.Dispute)
                .WithMany(d => d.Attachments)
                .HasForeignKey(x => x.DisputeId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // Notification
        builder.Entity<Notification>(e =>
        {
            e.Property(x => x.Type).HasConversion<string>().HasMaxLength(40);
            e.Property(x => x.Title).HasMaxLength(200).IsRequired();
            e.Property(x => x.Message).HasMaxLength(1000).IsRequired();
            e.Property(x => x.TargetUrl).HasMaxLength(300);
            e.HasIndex(x => new { x.UserId, x.IsRead, x.CreatedAtUtc });

            e.HasOne(x => x.User)
                .WithMany(u => u.Notifications)
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // CorporateInquiry
        builder.Entity<CorporateInquiry>(e =>
        {
            e.Property(x => x.CompanyName).HasMaxLength(200).IsRequired();
            e.Property(x => x.ContactName).HasMaxLength(150).IsRequired();
            e.Property(x => x.Email).HasMaxLength(200).IsRequired();
            e.Property(x => x.Phone).HasMaxLength(30).IsRequired();
            e.Property(x => x.ProductInterest).HasMaxLength(200).IsRequired();
            e.Property(x => x.EstimatedVolume).HasMaxLength(100).IsRequired();
            e.Property(x => x.Message).HasMaxLength(2000).IsRequired();
        });

        // AdminActionLog (immutable audit log)
        builder.Entity<AdminActionLog>(e =>
        {
            e.Property(x => x.ActorUserId).HasMaxLength(450).IsRequired();
            e.Property(x => x.ActorEmail).HasMaxLength(256).IsRequired();
            e.Property(x => x.TargetType).HasMaxLength(80).IsRequired();
            e.Property(x => x.TargetId).HasMaxLength(80).IsRequired();
            e.Property(x => x.Action).HasMaxLength(100).IsRequired();
            e.Property(x => x.Reason).HasMaxLength(1000);
            e.Property(x => x.Details).HasMaxLength(2000);
            e.HasIndex(x => x.CreatedAtUtc);
        });

        // Conversation (1-on-1 Buyer <-> Seller chat)
        builder.Entity<Conversation>(e =>
        {
            e.HasIndex(x => new { x.BuyerUserId, x.SellerBusinessProfileId }).IsUnique();
            e.HasIndex(x => x.UpdatedAtUtc);

            e.HasOne(x => x.BuyerUser)
                .WithMany()
                .HasForeignKey(x => x.BuyerUserId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(x => x.SellerBusinessProfile)
                .WithMany()
                .HasForeignKey(x => x.SellerBusinessProfileId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // ChatMessage
        builder.Entity<ChatMessage>(e =>
        {
            e.Property(x => x.Body).HasMaxLength(1500).IsRequired();
            e.HasIndex(x => new { x.ConversationId, x.SentAtUtc });

            e.HasOne(x => x.Conversation)
                .WithMany(c => c.Messages)
                .HasForeignKey(x => x.ConversationId)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(x => x.SenderUser)
                .WithMany()
                .HasForeignKey(x => x.SenderUserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // StoreFollow (Buyer following Seller storefront)
        builder.Entity<StoreFollow>(e =>
        {
            e.HasIndex(x => new { x.FollowerUserId, x.SellerBusinessProfileId }).IsUnique();
            e.HasIndex(x => x.SellerBusinessProfileId);

            e.HasOne(x => x.FollowerUser)
                .WithMany()
                .HasForeignKey(x => x.FollowerUserId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(x => x.SellerBusinessProfile)
                .WithMany()
                .HasForeignKey(x => x.SellerBusinessProfileId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
