using ForensicPlatform.Domain.Common;

namespace ForensicPlatform.Domain.Entities;

public class Vendor : BaseEntity, ITenantEntity
{
    public Guid TenantId { get; set; }
    public string VendorCode { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? TaxNumber { get; set; }
    public string? RegistrationNumber { get; set; }
    public string? ContactEmail { get; set; }
    public string? ContactPhone { get; set; }
    public string? Address { get; set; }
    public bool IsBlacklisted { get; set; }
    public bool IsSuspended { get; set; }
    public bool IsRelatedParty { get; set; }
    public decimal? RiskScore { get; set; }
    public string? BankAccount { get; set; }
    public string? ExternalId { get; set; }
    public ICollection<Payment> Payments { get; set; } = [];
    public ICollection<PurchaseOrder> PurchaseOrders { get; set; } = [];
}
