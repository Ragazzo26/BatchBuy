namespace BatchBuy.Models;

public class BusinessAddress
{
    public int Id { get; set; }
    public int BusinessProfileId { get; set; }
    public BusinessProfile BusinessProfile { get; set; } = null!;

    public string Title { get; set; } = string.Empty;
    public string? RecipientName { get; set; }
    public string? RecipientPhone { get; set; }
    public string City { get; set; } = string.Empty;
    public string District { get; set; } = string.Empty;
    public string? Neighborhood { get; set; }
    public string StreetLine { get; set; } = string.Empty; // Reused for Cadde / Sokak
    public string? BuildingNumber { get; set; }
    public string? ApartmentOrOfficeNo { get; set; }
    public string PostalCode { get; set; } = string.Empty;
    public string? FullAddress { get; set; } // Optional additional delivery details (not a duplicate of structured fields)
    public string? Directions { get; set; }
    public string NormalizedKey { get; set; } = string.Empty;
    public bool IsDefault { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
