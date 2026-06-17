using ForensicPlatform.Application.Common.Interfaces;
using ForensicPlatform.Domain.Entities;
using ForensicPlatform.Domain.Enums;
using ForensicPlatform.Infrastructure.DataSources;
using ForensicPlatform.Infrastructure.ErpConnectors;
using ForensicPlatform.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ForensicPlatform.Infrastructure.Services;

public interface IErpImportService
{
    Task<ImportJob> RunImportAsync(Guid connectionId, CancellationToken cancellationToken = default);
}

public class ErpImportService(
    ApplicationDbContext db,
    SageEvolutionConnector sageConnector,
    SapConnector sapConnector,
    GenericFileConnector fileConnector,
    PromunConnector promunConnector,
    IAutoAnalyticsService autoAnalytics,
    ILiveNotificationDispatcher liveNotifications,
    ITransactionFlagService transactionFlags,
    IAuditLogService auditLog) : IErpImportService
{
    public async Task<ImportJob> RunImportAsync(Guid connectionId, CancellationToken cancellationToken = default)
    {
        var connection = await db.ErpConnections.FirstOrDefaultAsync(c => c.Id == connectionId, cancellationToken)
            ?? throw new InvalidOperationException("ERP connection not found.");

        var job = new ImportJob
        {
            TenantId = connection.TenantId,
            ErpConnectionId = connectionId,
            JobType = connection.ConnectorType.ToString(),
            Status = "Running",
            StartedAt = DateTime.UtcNow
        };
        db.ImportJobs.Add(job);
        await db.SaveChangesAsync(cancellationToken);

        AutoAnalyticsResult? analytics = null;
        try
        {
            var connector = GetConnector(connection);
            var result = await connector.ImportAsync(connection, cancellationToken);
            job.RecordsProcessed = result.Processed;
            job.RecordsFailed = result.Failed;
            job.Status = result.Failed > 0 ? "CompletedWithErrors" : "Completed";
            connection.LastSyncAt = DateTime.UtcNow;
            connection.LastSyncStatus = job.Status;
            connection.LastSyncError = result.Failed > 0 ? $"{result.Failed} records failed" : null;

            if (result.Processed > 0)
            {
                analytics = await autoAnalytics.RunAllEnginesAsync(connection.TenantId, cancellationToken);
                var source = LiveConnectionHelper.IsVerifiedLiveConnection(connection)
                    ? TransactionFlagSource.RealTimeSync
                    : TransactionFlagSource.ImportScan;
                await transactionFlags.ScanImportedPaymentsAsync(
                    connection.TenantId, source, notifyLive: true, cancellationToken: cancellationToken);
                await transactionFlags.SyncFlagsFromAlertsAsync(connection.TenantId, cancellationToken);
            }

            await auditLog.LogAsync(
                connection.TenantId,
                null,
                "ErpSyncCompleted",
                "ErpConnection",
                connectionId,
                newValues: System.Text.Json.JsonSerializer.Serialize(new
                {
                    connection.Name,
                    result.Processed,
                    result.Failed,
                    analytics?.TotalFindings
                }),
                cancellationToken: cancellationToken);

            await liveNotifications.NotifyTenantAsync(
                connection.TenantId,
                new LiveNotificationMessage(
                    "DataSync",
                    $"{connection.Name} sync completed",
                    $"Imported {result.Processed} records. Analysis found {analytics?.TotalFindings ?? 0} findings.",
                    result.Failed > 0 ? "Warning" : "Info"),
                requireVerifiedLive: false,
                cancellationToken);
        }
        catch (Exception ex)
        {
            job.Status = "Failed";
            job.ErrorMessage = ex.Message;
            connection.LastSyncStatus = "Failed";
            connection.LastSyncError = ex.Message;

            await liveNotifications.NotifyTenantAsync(
                connection.TenantId,
                new LiveNotificationMessage(
                    "DataSync",
                    $"{connection.Name} sync failed",
                    ex.Message,
                    "Critical"),
                requireVerifiedLive: false,
                cancellationToken);
        }

        job.CompletedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return job;
    }

    private IErpConnector GetConnector(ErpConnection connection) => connection.IntegrationMethod switch
    {
        IntegrationMethod.OpenEdgeOdbc => promunConnector,
        IntegrationMethod.DirectDatabase => sageConnector,
        IntegrationMethod.RestApi => sapConnector,
        IntegrationMethod.FileImport => fileConnector,
        _ => fileConnector
    };
}

public record ImportResult(int Processed, int Failed);

public interface IErpConnector
{
    Task<ImportResult> ImportAsync(ErpConnection connection, CancellationToken cancellationToken = default);
}
