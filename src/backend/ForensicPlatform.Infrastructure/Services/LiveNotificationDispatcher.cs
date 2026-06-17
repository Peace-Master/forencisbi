using ForensicPlatform.Application.Common;
using ForensicPlatform.Application.Common.Interfaces;
using ForensicPlatform.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace ForensicPlatform.Infrastructure.Services;

public record LiveNotificationMessage(
    string Type,
    string Title,
    string Message,
    string Severity = "Info",
    DateTime Timestamp = default,
    Dictionary<string, object>? Data = null)
{
    public DateTime Timestamp { get; init; } = Timestamp == default ? DateTime.UtcNow : Timestamp;
}

public interface ILiveNotificationDispatcher
{
    Task<bool> TenantHasLiveConnectionsAsync(Guid tenantId, CancellationToken cancellationToken = default);
    Task NotifyTenantAsync(
        Guid tenantId,
        LiveNotificationMessage message,
        bool requireVerifiedLive = true,
        CancellationToken cancellationToken = default);
}

public class LiveNotificationDispatcher(
    ApplicationDbContext db,
    ILiveNotificationPublisher publisher,
    INotificationService notifications) : ILiveNotificationDispatcher
{
    public async Task<bool> TenantHasLiveConnectionsAsync(Guid tenantId, CancellationToken cancellationToken = default)
    {
        var connections = await db.ErpConnections
            .Where(c => c.TenantId == tenantId && c.IsActive && !c.IsDeleted)
            .ToListAsync(cancellationToken);

        foreach (var connection in connections)
        {
            if (await DataSources.LiveConnectionHelper.IsVerifiedLiveConnectionAsync(db, connection, cancellationToken))
                return true;
        }

        return false;
    }

    public async Task NotifyTenantAsync(
        Guid tenantId,
        LiveNotificationMessage message,
        bool requireVerifiedLive = true,
        CancellationToken cancellationToken = default)
    {
        var shouldNotify = requireVerifiedLive
            ? await TenantHasLiveConnectionsAsync(tenantId, cancellationToken)
            : await DataSourceReadiness.HasActiveDataSourceAsync(db, tenantId, cancellationToken);

        if (!shouldNotify)
            return;

        await publisher.PublishToTenantAsync(tenantId, message, cancellationToken);

        await notifications.SendLiveNotificationAsync(
            tenantId,
            message.Type,
            message.Title,
            message.Message,
            message.Severity,
            cancellationToken);
    }
}

public interface ILiveNotificationPublisher
{
    Task PublishToTenantAsync(Guid tenantId, LiveNotificationMessage message, CancellationToken cancellationToken = default);
}

public class LoggingLiveNotificationPublisher(ILogger<LoggingLiveNotificationPublisher> logger) : ILiveNotificationPublisher
{
    public Task PublishToTenantAsync(Guid tenantId, LiveNotificationMessage message, CancellationToken cancellationToken = default)
    {
        logger.LogInformation("[LiveNotify][{TenantId}] {Type}: {Title} — {Message}", tenantId, message.Type, message.Title, message.Message);
        return Task.CompletedTask;
    }
}
