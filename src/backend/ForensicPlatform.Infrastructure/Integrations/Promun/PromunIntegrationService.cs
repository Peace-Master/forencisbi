using System.Text.Json;
using ForensicPlatform.Application.Common.Interfaces;
using ForensicPlatform.Domain.Entities;
using ForensicPlatform.Domain.Entities.Integration;
using ForensicPlatform.Application.Common.Interfaces;
using ForensicPlatform.Domain.Enums;
using ForensicPlatform.Infrastructure.Integrations.Odbc;
using ForensicPlatform.Infrastructure.Integrations.Promun;
using ForensicPlatform.Infrastructure.Persistence;
using ForensicPlatform.Infrastructure.Security;
using ForensicPlatform.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace ForensicPlatform.Infrastructure.Integrations.Promun;

public class PromunIntegrationService(
    ApplicationDbContext db,
    OdbcHttpClient odbcClient,
    PromunEtlPipeline etlPipeline,
    ICredentialVaultService vault,
    IAutoAnalyticsService autoAnalytics,
    ILiveNotificationDispatcher liveNotifications,
    ITransactionFlagService transactionFlags,
    IAuditLogService auditLog,
    ILogger<PromunIntegrationService> logger) : IPromunIntegrationService
{
    public async Task<ErpConnection> CreatePromunConnectionAsync(
        Guid tenantId, string name, OdbcConnectionDto odbc, ImportSchedule schedule, CancellationToken cancellationToken = default)
    {
        var connection = new ErpConnection
        {
            TenantId = tenantId,
            Name = name,
            ConnectorType = ErpConnectorType.Promun,
            IntegrationMethod = IntegrationMethod.OpenEdgeOdbc,
            Schedule = schedule,
            IsActive = true,
            ConnectionConfigJson = JsonSerializer.Serialize(new { odbc.ServerName, odbc.DatabaseName, odbc.Port })
        };
        db.ErpConnections.Add(connection);
        await db.SaveChangesAsync(cancellationToken);

        db.Set<OdbcConnectionProfile>().Add(new OdbcConnectionProfile
        {
            TenantId = tenantId,
            ErpConnectionId = connection.Id,
            ServerName = odbc.ServerName,
            DatabaseName = odbc.DatabaseName,
            Port = odbc.Port,
            DriverType = odbc.DriverType,
            Dsn = odbc.Dsn,
            UseDsn = odbc.UseDsn,
            UseSsl = odbc.UseSsl,
            ReadOnly = odbc.ReadOnly,
            PoolSize = odbc.PoolSize,
            EncryptedUsername = vault.Encrypt(odbc.Username),
            EncryptedPassword = vault.Encrypt(odbc.Password),
            AllowedIpRanges = odbc.AllowedIpRanges
        });

        db.Set<SyncScheduleConfig>().Add(new SyncScheduleConfig
        {
            TenantId = tenantId,
            ErpConnectionId = connection.Id,
            Schedule = schedule,
            IsEnabled = true,
            NextRunAt = CalculateNextRun(schedule)
        });

        foreach (var defaultMapping in PromunDefaultMappings.GetDefaults())
        {
            db.Set<TableMapping>().Add(new TableMapping
            {
                TenantId = tenantId,
                ErpConnectionId = connection.Id,
                DataModule = defaultMapping.DataModule,
                SourceSchema = defaultMapping.SourceSchema,
                SourceTable = defaultMapping.SourceTable,
                TargetEntity = defaultMapping.TargetEntity,
                FieldMappingsJson = JsonSerializer.Serialize(defaultMapping.FieldMappings),
                IncrementalColumn = defaultMapping.IncrementalColumn,
                CdcEnabled = defaultMapping.CdcEnabled,
                IsEnabled = defaultMapping.IsEnabled
            });
        }

        db.Set<IntegrationHealthSnapshot>().Add(new IntegrationHealthSnapshot
        {
            TenantId = tenantId,
            ErpConnectionId = connection.Id,
            IsConnected = false,
            StatusMessage = "Awaiting first connectivity test"
        });

        await db.SaveChangesAsync(cancellationToken);
        return connection;
    }

    public async Task<OdbcTestResult> TestConnectionAsync(Guid connectionId, CancellationToken cancellationToken = default)
    {
        var payload = await BuildConnectionPayloadAsync(connectionId, cancellationToken);
        var result = await odbcClient.TestConnectionAsync(payload, cancellationToken);
        var profile = await GetProfileAsync(connectionId, cancellationToken);
        profile.LastTestedAt = DateTime.UtcNow;
        profile.LastTestStatus = result.Success ? "Connected" : result.Message;
        await UpdateHealthAsync(connectionId, result.Success, result.Message, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        return result;
    }

    public async Task<OdbcTestResult> TestConnectionAsync(Guid tenantId, OdbcConnectionDto config, CancellationToken cancellationToken = default)
    {
        return await odbcClient.TestConnectionAsync(BuildPayload(config), cancellationToken);
    }

    public async Task<IReadOnlyList<SchemaTableDto>> DiscoverSchemaAsync(Guid connectionId, CancellationToken cancellationToken = default)
    {
        var payload = await BuildConnectionPayloadAsync(connectionId, cancellationToken);
        return await odbcClient.DiscoverTablesAsync(payload, cancellationToken);
    }

    public async Task<IReadOnlyList<SchemaColumnDto>> GetTableColumnsAsync(Guid connectionId, string schema, string table, CancellationToken cancellationToken = default)
    {
        var payload = await BuildConnectionPayloadAsync(connectionId, cancellationToken);
        return await odbcClient.GetColumnsAsync(payload, schema, table, cancellationToken);
    }

    public async Task<TablePreviewDto> PreviewTableAsync(Guid connectionId, string schema, string table, int limit = 50, CancellationToken cancellationToken = default)
    {
        var payload = await BuildConnectionPayloadAsync(connectionId, cancellationToken);
        return await odbcClient.PreviewTableAsync(payload, schema, table, limit, cancellationToken);
    }

    public async Task<TableMappingDto> SaveTableMappingAsync(Guid connectionId, TableMappingDto mapping, CancellationToken cancellationToken = default)
    {
        var entity = mapping.Id.HasValue
            ? await db.Set<TableMapping>().FirstOrDefaultAsync(m => m.Id == mapping.Id && m.ErpConnectionId == connectionId, cancellationToken)
            : null;

        if (entity is null)
        {
            var connection = await db.ErpConnections.FirstAsync(c => c.Id == connectionId, cancellationToken);
            entity = new TableMapping { TenantId = connection.TenantId, ErpConnectionId = connectionId };
            db.Set<TableMapping>().Add(entity);
        }

        entity.DataModule = mapping.DataModule;
        entity.SourceSchema = mapping.SourceSchema;
        entity.SourceTable = mapping.SourceTable;
        entity.TargetEntity = mapping.TargetEntity;
        entity.FieldMappingsJson = JsonSerializer.Serialize(mapping.FieldMappings);
        entity.IncrementalColumn = mapping.IncrementalColumn;
        entity.CdcEnabled = mapping.CdcEnabled;
        entity.IsEnabled = mapping.IsEnabled;
        await db.SaveChangesAsync(cancellationToken);

        return ToDto(entity);
    }

    public async Task<IReadOnlyList<TableMappingDto>> GetTableMappingsAsync(Guid connectionId, CancellationToken cancellationToken = default)
    {
        var mappings = await db.Set<TableMapping>()
            .Where(m => m.ErpConnectionId == connectionId && !m.IsDeleted)
            .OrderBy(m => m.DataModule)
            .ToListAsync(cancellationToken);
        return mappings.Select(ToDto).ToList();
    }

    public async Task<SyncJobRun> RunSyncAsync(Guid connectionId, ImportSchedule trigger, CancellationToken cancellationToken = default)
    {
        var connection = await db.ErpConnections
            .FirstOrDefaultAsync(c => c.Id == connectionId, cancellationToken)
            ?? throw new InvalidOperationException("Connection not found");

        var job = new SyncJobRun
        {
            TenantId = connection.TenantId,
            ErpConnectionId = connectionId,
            Status = SyncJobStatus.Running,
            TriggeredBy = trigger,
            StartedAt = DateTime.UtcNow
        };
        db.Set<SyncJobRun>().Add(job);
        await db.SaveChangesAsync(cancellationToken);

        var payload = await BuildConnectionPayloadAsync(connectionId, cancellationToken);
        var mappings = await db.Set<TableMapping>()
            .Where(m => m.ErpConnectionId == connectionId && m.IsEnabled && !m.IsDeleted)
            .ToListAsync(cancellationToken);

        var totalImported = 0;
        var totalFailed = 0;
        var tablesProcessed = 0;
        var details = new List<object>();

        foreach (var mapping in mappings)
        {
            try
            {
                var (columns, rows, count, mode) = await odbcClient.ExtractTableAsync(payload, mapping, cancellationToken);
                var (imported, failed, watermark) = await etlPipeline.LoadAsync(connection.TenantId, mapping, rows, cancellationToken);
                if (watermark != null) mapping.LastWatermark = watermark;
                mapping.UpdatedAt = DateTime.UtcNow;
                totalImported += imported;
                totalFailed += failed;
                tablesProcessed++;
                details.Add(new { mapping.SourceTable, mapping.TargetEntity, extracted = count, imported, failed, mode });
            }
            catch (Exception ex)
            {
                totalFailed++;
                details.Add(new { mapping.SourceTable, error = ex.Message });
                logger.LogError(ex, "Sync failed for mapping {Table}", mapping.SourceTable);
            }
        }

        job.RecordsImported = totalImported;
        job.RecordsFailed = totalFailed;
        job.TablesProcessed = tablesProcessed;
        job.DataQualityScore = CalculateDataQuality(totalImported, totalFailed);
        job.IntegrationHealthScore = CalculateHealthScore(totalImported, totalFailed, tablesProcessed, mappings.Count);
        job.Status = totalFailed > 0 ? SyncJobStatus.CompletedWithErrors : SyncJobStatus.Completed;
        job.CompletedAt = DateTime.UtcNow;
        if (totalImported > 0)
        {
            var analytics = await autoAnalytics.RunAllEnginesAsync(connection.TenantId, cancellationToken);
            await transactionFlags.ScanImportedPaymentsAsync(
                connection.TenantId, TransactionFlagSource.RealTimeSync, notifyLive: true, cancellationToken: cancellationToken);
            await transactionFlags.SyncFlagsFromAlertsAsync(connection.TenantId, cancellationToken);
            details.Add(new
            {
                autoAnalytics = new
                {
                    analytics.TotalFindings,
                    analytics.EnginesRun,
                    engines = analytics.Results.Select(r => new { r.Engine, r.FindingsCount, r.Success })
                }
            });
        }

        job.DetailsJson = JsonSerializer.Serialize(details);

        connection.LastSyncAt = DateTime.UtcNow;
        connection.LastSyncStatus = job.Status.ToString();
        connection.LastSyncError = totalFailed > 0 ? $"{totalFailed} records failed" : null;

        var schedule = await db.Set<SyncScheduleConfig>().FirstOrDefaultAsync(s => s.ErpConnectionId == connectionId, cancellationToken);
        if (schedule != null)
        {
            schedule.LastRunAt = DateTime.UtcNow;
            schedule.NextRunAt = CalculateNextRun(schedule.Schedule);
        }

        await UpdateHealthSnapshotAsync(connectionId, job, cancellationToken);
        await auditLog.LogAsync(
            connection.TenantId,
            null,
            "PromunSyncCompleted",
            "ErpConnection",
            connectionId,
            newValues: JsonSerializer.Serialize(new { totalImported, totalFailed, tablesProcessed }),
            cancellationToken: cancellationToken);
        await db.SaveChangesAsync(cancellationToken);

        var findings = 0;
        if (totalImported > 0 && job.DetailsJson != null)
        {
            try
            {
                var detailsDoc = JsonDocument.Parse(job.DetailsJson);
                foreach (var item in detailsDoc.RootElement.EnumerateArray())
                {
                    if (item.TryGetProperty("autoAnalytics", out var aa) && aa.TryGetProperty("TotalFindings", out var tf))
                        findings = tf.GetInt32();
                }
            }
            catch { /* ignore parse errors */ }
        }

        await liveNotifications.NotifyTenantAsync(
            connection.TenantId,
            new LiveNotificationMessage(
                "PromunSync",
                $"{connection.Name} sync completed",
                $"Imported {totalImported} records from Promun. Analysis found {findings} findings.",
                totalFailed > 0 ? "Warning" : "Info"),
            requireVerifiedLive: false,
            cancellationToken);

        return job;
    }

    public async Task<SyncDashboardDto> GetDashboardAsync(Guid connectionId, CancellationToken cancellationToken = default)
    {
        var connection = await db.ErpConnections.FirstAsync(c => c.Id == connectionId, cancellationToken);
        var health = await db.Set<IntegrationHealthSnapshot>().FirstOrDefaultAsync(h => h.ErpConnectionId == connectionId, cancellationToken);
        var profile = await GetProfileAsync(connectionId, cancellationToken);
        var history = await db.Set<SyncJobRun>()
            .Where(j => j.ErpConnectionId == connectionId && !j.IsDeleted)
            .OrderByDescending(j => j.StartedAt)
            .Take(20)
            .Select(j => new SyncHistoryItemDto(j.Id, j.Status.ToString(), j.RecordsImported, j.RecordsFailed, j.DataQualityScore, j.StartedAt, j.CompletedAt))
            .ToListAsync(cancellationToken);

        return new SyncDashboardDto(
            connectionId,
            connection.Name,
            health?.IsConnected ?? false,
            profile.LastTestStatus,
            connection.LastSyncAt,
            health?.TotalRecordsImported ?? 0,
            health?.TotalRecordsFailed ?? 0,
            health?.DataQualityScore ?? 0,
            health?.IntegrationHealthScore ?? 0,
            history);
    }

    private async Task UpdateHealthSnapshotAsync(Guid connectionId, SyncJobRun job, CancellationToken cancellationToken)
    {
        var health = await db.Set<IntegrationHealthSnapshot>().FirstOrDefaultAsync(h => h.ErpConnectionId == connectionId, cancellationToken);
        if (health is null) return;
        health.LastSyncAt = job.CompletedAt;
        health.TotalRecordsImported += job.RecordsImported;
        health.TotalRecordsFailed += job.RecordsFailed;
        health.DataQualityScore = job.DataQualityScore;
        health.IntegrationHealthScore = job.IntegrationHealthScore;
        health.StatusMessage = job.Status.ToString();
    }

    private async Task UpdateHealthAsync(Guid connectionId, bool connected, string message, CancellationToken cancellationToken)
    {
        var health = await db.Set<IntegrationHealthSnapshot>().FirstOrDefaultAsync(h => h.ErpConnectionId == connectionId, cancellationToken);
        if (health is null) return;
        health.IsConnected = connected;
        health.StatusMessage = message;
    }

    private async Task<OdbcConnectionProfile> GetProfileAsync(Guid connectionId, CancellationToken cancellationToken) =>
        await db.Set<OdbcConnectionProfile>().FirstAsync(p => p.ErpConnectionId == connectionId, cancellationToken);

    private async Task<object> BuildConnectionPayloadAsync(Guid connectionId, CancellationToken cancellationToken)
    {
        var profile = await GetProfileAsync(connectionId, cancellationToken);
        return new
        {
            server_name = profile.ServerName,
            database_name = profile.DatabaseName,
            port = profile.Port,
            driver_type = profile.DriverType.ToString(),
            dsn = profile.Dsn,
            use_dsn = profile.UseDsn,
            use_ssl = profile.UseSsl,
            read_only = profile.ReadOnly,
            pool_size = profile.PoolSize,
            username = vault.Decrypt(profile.EncryptedUsername),
            password = vault.Decrypt(profile.EncryptedPassword)
        };
    }

    private static object BuildPayload(OdbcConnectionDto config) => new
    {
        server_name = config.ServerName,
        database_name = config.DatabaseName,
        port = config.Port,
        driver_type = config.DriverType.ToString(),
        dsn = config.Dsn,
        use_dsn = config.UseDsn,
        use_ssl = config.UseSsl,
        read_only = config.ReadOnly,
        pool_size = config.PoolSize,
        username = config.Username,
        password = config.Password
    };

    private static TableMappingDto ToDto(TableMapping m) => new(
        m.Id,
        m.DataModule,
        m.SourceSchema,
        m.SourceTable,
        m.TargetEntity,
        JsonSerializer.Deserialize<List<FieldMappingDto>>(m.FieldMappingsJson) ?? [],
        m.IncrementalColumn,
        m.CdcEnabled,
        m.IsEnabled);

    private static decimal CalculateDataQuality(int imported, int failed)
    {
        if (imported + failed == 0) return 100m;
        return Math.Round((decimal)imported / (imported + failed) * 100m, 2);
    }

    private static decimal CalculateHealthScore(int imported, int failed, int tablesProcessed, int totalMappings)
    {
        var quality = CalculateDataQuality(imported, failed);
        var coverage = totalMappings == 0 ? 0 : (decimal)tablesProcessed / totalMappings * 100m;
        return Math.Round((quality * 0.7m) + (coverage * 0.3m), 2);
    }

    public static DateTime? CalculateNextRun(ImportSchedule schedule) => schedule switch
    {
        ImportSchedule.RealTime => DateTime.UtcNow.AddMinutes(1),
        ImportSchedule.Every5Minutes => DateTime.UtcNow.AddMinutes(5),
        ImportSchedule.Hourly => DateTime.UtcNow.AddHours(1),
        ImportSchedule.Daily => DateTime.UtcNow.AddDays(1),
        ImportSchedule.Weekly => DateTime.UtcNow.AddDays(7),
        _ => null
    };
}
