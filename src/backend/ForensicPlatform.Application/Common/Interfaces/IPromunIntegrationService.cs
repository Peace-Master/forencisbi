using ForensicPlatform.Domain.Entities;
using ForensicPlatform.Domain.Entities.Integration;
using ForensicPlatform.Domain.Enums;

namespace ForensicPlatform.Application.Common.Interfaces;

public record OdbcConnectionDto(
    string ServerName,
    string DatabaseName,
    int Port,
    OdbcDriverType DriverType,
    string? Dsn,
    bool UseDsn,
    bool UseSsl,
    bool ReadOnly,
    int PoolSize,
    string Username,
    string Password,
    string? AllowedIpRanges);

public record OdbcTestResult(bool Success, string Message, int LatencyMs);

public record SchemaTableDto(string Schema, string Name, string Type, int? ColumnCount);

public record SchemaColumnDto(string Name, string DataType, int? Size, bool Nullable);

public record TablePreviewDto(IReadOnlyList<string> Columns, IReadOnlyList<Dictionary<string, object?>> Rows);

public record FieldMappingDto(string SourceField, string TargetField, string? Transform);

public record TableMappingDto(
    Guid? Id,
    PromunDataModule DataModule,
    string SourceSchema,
    string SourceTable,
    string TargetEntity,
    IReadOnlyList<FieldMappingDto> FieldMappings,
    string? IncrementalColumn,
    bool CdcEnabled,
    bool IsEnabled);

public record SyncDashboardDto(
    Guid ConnectionId,
    string ConnectionName,
    bool IsConnected,
    string? ConnectionStatus,
    DateTime? LastSyncAt,
    int RecordsImported,
    int RecordsFailed,
    decimal DataQualityScore,
    decimal IntegrationHealthScore,
    IReadOnlyList<SyncHistoryItemDto> History);

public record SyncHistoryItemDto(
    Guid JobId,
    string Status,
    int RecordsImported,
    int RecordsFailed,
    decimal DataQualityScore,
    DateTime StartedAt,
    DateTime? CompletedAt);

public interface IPromunIntegrationService
{
    Task<OdbcTestResult> TestConnectionAsync(Guid connectionId, CancellationToken cancellationToken = default);
    Task<OdbcTestResult> TestConnectionAsync(Guid tenantId, OdbcConnectionDto config, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<SchemaTableDto>> DiscoverSchemaAsync(Guid connectionId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<SchemaColumnDto>> GetTableColumnsAsync(Guid connectionId, string schema, string table, CancellationToken cancellationToken = default);
    Task<TablePreviewDto> PreviewTableAsync(Guid connectionId, string schema, string table, int limit = 50, CancellationToken cancellationToken = default);
    Task<TableMappingDto> SaveTableMappingAsync(Guid connectionId, TableMappingDto mapping, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TableMappingDto>> GetTableMappingsAsync(Guid connectionId, CancellationToken cancellationToken = default);
    Task<SyncJobRun> RunSyncAsync(Guid connectionId, ImportSchedule trigger, CancellationToken cancellationToken = default);
    Task<SyncDashboardDto> GetDashboardAsync(Guid connectionId, CancellationToken cancellationToken = default);
    Task<ErpConnection> CreatePromunConnectionAsync(Guid tenantId, string name, OdbcConnectionDto odbc, ImportSchedule schedule, CancellationToken cancellationToken = default);
}
