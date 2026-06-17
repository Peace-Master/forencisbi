using ForensicPlatform.Domain.Common;
using ForensicPlatform.Domain.Enums;

namespace ForensicPlatform.Domain.Entities;

public class ForensicAlert : BaseEntity, ITenantEntity
{
    public Guid TenantId { get; set; }
    public AnalyticsEngineType EngineType { get; set; }
    public AlertSeverity Severity { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string? EntityType { get; set; }
    public Guid? EntityId { get; set; }
    public decimal? RiskScore { get; set; }
    public decimal? FraudProbability { get; set; }
    public bool IsAcknowledged { get; set; }
    public bool IsResolved { get; set; }
    public Guid? AssignedToUserId { get; set; }
    public Guid? InvestigationCaseId { get; set; }
    public string? MetadataJson { get; set; }
    public InvestigationCase? InvestigationCase { get; set; }
}

public class InvestigationCase : BaseEntity, ITenantEntity
{
    public Guid TenantId { get; set; }
    public string CaseNumber { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public CaseStatus Status { get; set; } = CaseStatus.Open;
    public AlertSeverity Priority { get; set; } = AlertSeverity.Medium;
    public Guid? AssignedToUserId { get; set; }
    public Guid? CreatedByUserId { get; set; }
    public DateTime? ClosedAt { get; set; }
    public string? Findings { get; set; }
    public string? Recommendations { get; set; }
    public ICollection<CaseNote> Notes { get; set; } = [];
    public ICollection<CaseAttachment> Attachments { get; set; } = [];
    public ICollection<ForensicAlert> Alerts { get; set; } = [];
}

public class CaseNote : BaseEntity, ITenantEntity
{
    public Guid TenantId { get; set; }
    public Guid CaseId { get; set; }
    public Guid AuthorUserId { get; set; }
    public string Content { get; set; } = string.Empty;
    public InvestigationCase Case { get; set; } = null!;
}

public class CaseAttachment : BaseEntity, ITenantEntity
{
    public Guid TenantId { get; set; }
    public Guid CaseId { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string StoragePath { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long FileSize { get; set; }
    public InvestigationCase Case { get; set; } = null!;
}
