using ForensicPlatform.Domain.Entities;

namespace ForensicPlatform.Domain.Entities.Integration;

public class OdbcConnectionProfile : Common.BaseEntity, Common.ITenantEntity
{
    public Guid TenantId { get; set; }
    public Guid ErpConnectionId { get; set; }
    public string ServerName { get; set; } = string.Empty;
    public string DatabaseName { get; set; } = string.Empty;
    public int Port { get; set; } = 9998;
    public Enums.OdbcDriverType DriverType { get; set; } = Enums.OdbcDriverType.OpenEdge;
    public string? Dsn { get; set; }
    public bool UseDsn { get; set; }
    public bool UseSsl { get; set; }
    public bool ReadOnly { get; set; } = true;
    public int PoolSize { get; set; } = 5;
    public string EncryptedUsername { get; set; } = string.Empty;
    public string EncryptedPassword { get; set; } = string.Empty;
    public string? AllowedIpRanges { get; set; }
    public DateTime? LastTestedAt { get; set; }
    public string? LastTestStatus { get; set; }
    public ErpConnection ErpConnection { get; set; } = null!;
}

public class TableMapping : Common.BaseEntity, Common.ITenantEntity
{
    public Guid TenantId { get; set; }
    public Guid ErpConnectionId { get; set; }
    public Enums.PromunDataModule DataModule { get; set; }
    public string SourceSchema { get; set; } = "PUB";
    public string SourceTable { get; set; } = string.Empty;
    public string TargetEntity { get; set; } = string.Empty;
    public string FieldMappingsJson { get; set; } = "[]";
    public string? IncrementalColumn { get; set; }
    public string? LastWatermark { get; set; }
    public bool IsEnabled { get; set; } = true;
    public bool CdcEnabled { get; set; }
    public ErpConnection ErpConnection { get; set; } = null!;
}

public class SyncScheduleConfig : Common.BaseEntity, Common.ITenantEntity
{
    public Guid TenantId { get; set; }
    public Guid ErpConnectionId { get; set; }
    public Enums.ImportSchedule Schedule { get; set; } = Enums.ImportSchedule.Daily;
    public bool IsEnabled { get; set; } = true;
    public DateTime? LastRunAt { get; set; }
    public DateTime? NextRunAt { get; set; }
    public ErpConnection ErpConnection { get; set; } = null!;
}

public class SyncJobRun : Common.BaseEntity, Common.ITenantEntity
{
    public Guid TenantId { get; set; }
    public Guid ErpConnectionId { get; set; }
    public Enums.SyncJobStatus Status { get; set; } = Enums.SyncJobStatus.Pending;
    public Enums.ImportSchedule TriggeredBy { get; set; }
    public int RecordsImported { get; set; }
    public int RecordsFailed { get; set; }
    public int TablesProcessed { get; set; }
    public decimal DataQualityScore { get; set; }
    public decimal IntegrationHealthScore { get; set; }
    public DateTime StartedAt { get; set; } = DateTime.UtcNow;
    public DateTime? CompletedAt { get; set; }
    public string? ErrorSummary { get; set; }
    public string? DetailsJson { get; set; }
    public ErpConnection ErpConnection { get; set; } = null!;
}

public class IntegrationHealthSnapshot : Common.BaseEntity, Common.ITenantEntity
{
    public Guid TenantId { get; set; }
    public Guid ErpConnectionId { get; set; }
    public bool IsConnected { get; set; }
    public DateTime? LastSyncAt { get; set; }
    public int TotalRecordsImported { get; set; }
    public int TotalRecordsFailed { get; set; }
    public decimal DataQualityScore { get; set; }
    public decimal IntegrationHealthScore { get; set; }
    public string? StatusMessage { get; set; }
    public ErpConnection ErpConnection { get; set; } = null!;
}
