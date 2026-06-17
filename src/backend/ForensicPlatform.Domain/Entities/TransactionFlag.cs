using ForensicPlatform.Domain.Common;
using ForensicPlatform.Domain.Enums;

namespace ForensicPlatform.Domain.Entities;

public class TransactionFlag : BaseEntity, ITenantEntity
{
    public Guid TenantId { get; set; }
    public Guid PaymentId { get; set; }
    public string Reason { get; set; } = string.Empty;
    public TransactionFlagSource Source { get; set; }
    public AnalyticsEngineType? EngineType { get; set; }
    public Guid? FlaggedByUserId { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime FlaggedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ClearedAt { get; set; }
    public Guid? ClearedByUserId { get; set; }
    public string? AlertId { get; set; }
    public Payment Payment { get; set; } = null!;
}
