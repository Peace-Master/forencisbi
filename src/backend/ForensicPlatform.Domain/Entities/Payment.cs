using ForensicPlatform.Domain.Common;
using ForensicPlatform.Domain.Enums;

namespace ForensicPlatform.Domain.Entities;
public class Payment : BaseEntity, ITenantEntity
{
    public Guid TenantId { get; set; }
    public string PaymentNumber { get; set; } = string.Empty;
    public string? InvoiceNumber { get; set; }
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "USD";
    public DateTime PaymentDate { get; set; }
    public Guid? VendorId { get; set; }
    public string? VendorName { get; set; }
    public string? Department { get; set; }
    public string? CostCenter { get; set; }
    public string? Description { get; set; }
    public string? InitiatedBy { get; set; }
    public string? ApprovedBy { get; set; }
    public string? PaymentMethod { get; set; }
    public string? BankAccount { get; set; }
    public decimal? RiskScore { get; set; }
    public bool IsAnomaly { get; set; }
    public bool IsFlagged { get; set; }
    public string? FlagReason { get; set; }
    public DateTime? FlaggedAt { get; set; }
    public TransactionFlagSource? FlagSource { get; set; }
    public string? SourceSystem { get; set; }
    public string? ExternalId { get; set; }
    public Vendor? Vendor { get; set; }
}
