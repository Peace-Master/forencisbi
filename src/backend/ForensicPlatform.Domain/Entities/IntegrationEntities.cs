using ForensicPlatform.Domain.Common;
using ForensicPlatform.Domain.Enums;

namespace ForensicPlatform.Domain.Entities;

public class ErpConnection : BaseEntity, ITenantEntity
{
    public Guid TenantId { get; set; }
    public string Name { get; set; } = string.Empty;
    public ErpConnectorType ConnectorType { get; set; }
    public IntegrationMethod IntegrationMethod { get; set; }
    public ImportSchedule Schedule { get; set; }
    public string ConnectionConfigJson { get; set; } = "{}";
    public bool IsActive { get; set; } = true;
    public DateTime? LastSyncAt { get; set; }
    public string? LastSyncStatus { get; set; }
    public string? LastSyncError { get; set; }
    public ICollection<ImportJob> ImportJobs { get; set; } = [];
}

public class ImportJob : BaseEntity, ITenantEntity
{
    public Guid TenantId { get; set; }
    public Guid ErpConnectionId { get; set; }
    public string JobType { get; set; } = string.Empty;
    public string Status { get; set; } = "Pending";
    public int RecordsProcessed { get; set; }
    public int RecordsFailed { get; set; }
    public DateTime StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public string? ErrorMessage { get; set; }
    public ErpConnection ErpConnection { get; set; } = null!;
}

public class AuditLog : BaseEntity, ITenantEntity
{
    public Guid TenantId { get; set; }
    public Guid? UserId { get; set; }
    public string Action { get; set; } = string.Empty;
    public string EntityType { get; set; } = string.Empty;
    public Guid? EntityId { get; set; }
    public string? OldValues { get; set; }
    public string? NewValues { get; set; }
    public string? IpAddress { get; set; }
    public string? UserAgent { get; set; }
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
}

public class AnalyticsRun : BaseEntity, ITenantEntity
{
    public Guid TenantId { get; set; }
    public AnalyticsEngineType EngineType { get; set; }
    public string Status { get; set; } = "Running";
    public int FindingsCount { get; set; }
    public DateTime StartedAt { get; set; } = DateTime.UtcNow;
    public DateTime? CompletedAt { get; set; }
    public string? ResultSummaryJson { get; set; }
}
