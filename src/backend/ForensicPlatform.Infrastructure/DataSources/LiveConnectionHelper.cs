using ForensicPlatform.Domain.Entities;
using ForensicPlatform.Domain.Enums;
using ForensicPlatform.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ForensicPlatform.Infrastructure.DataSources;

public static class LiveConnectionHelper
{
    public static bool IsLiveIntegration(IntegrationMethod method) => method switch
    {
        IntegrationMethod.DirectDatabase or IntegrationMethod.OpenEdgeOdbc or IntegrationMethod.RestApi => true,
        _ => false
    };

    public static bool IsLiveCapable(ErpConnection connection) =>
        connection.IsActive && IsLiveIntegration(connection.IntegrationMethod);

    /// <summary>
    /// A connection is only "live" after a successful sync/test — not when merely configured.
    /// </summary>
    public static bool IsVerifiedLiveConnection(ErpConnection connection)
    {
        if (!IsLiveCapable(connection))
            return false;

        if (connection.LastSyncAt is null)
            return false;

        return IsSuccessfulSyncStatus(connection.LastSyncStatus);
    }

    public static async Task<bool> IsVerifiedLiveConnectionAsync(
        ApplicationDbContext db,
        ErpConnection connection,
        CancellationToken cancellationToken = default)
    {
        if (!IsLiveCapable(connection))
            return false;

        if (connection.IntegrationMethod == IntegrationMethod.OpenEdgeOdbc)
        {
            var health = await db.Set<Domain.Entities.Integration.IntegrationHealthSnapshot>()
                .AsNoTracking()
                .FirstOrDefaultAsync(h => h.ErpConnectionId == connection.Id, cancellationToken);
            if (health?.IsConnected == true)
                return true;
        }

        return IsVerifiedLiveConnection(connection);
    }

    public static string GetLiveState(ErpConnection connection)
    {
        if (!IsLiveIntegration(connection.IntegrationMethod))
            return "Batch";

        if (!connection.IsActive)
            return "Inactive";

        if (IsVerifiedLiveConnection(connection))
            return "Connected";

        return "Configured";
    }

    public static bool IsSuccessfulSyncStatus(string? status)
    {
        if (string.IsNullOrWhiteSpace(status))
            return false;

        if (status.Equals("Configured", StringComparison.OrdinalIgnoreCase))
            return false;

        return status.Contains("Completed", StringComparison.OrdinalIgnoreCase)
            || status.Equals("Running", StringComparison.OrdinalIgnoreCase);
    }

    [Obsolete("Use IsVerifiedLiveConnection — configured placeholders are not live.")]
    public static bool IsLiveConnection(ErpConnection connection) => IsVerifiedLiveConnection(connection);

    public static DateTime? CalculateNextSync(ErpConnection connection, DateTime? fromUtc = null)
    {
        var baseTime = fromUtc ?? connection.LastSyncAt ?? DateTime.UtcNow;
        return connection.Schedule switch
        {
            ImportSchedule.RealTime => baseTime.AddMinutes(1),
            ImportSchedule.Every5Minutes => baseTime.AddMinutes(5),
            ImportSchedule.Hourly => baseTime.AddHours(1),
            ImportSchedule.Daily => baseTime.AddDays(1),
            ImportSchedule.Weekly => baseTime.AddDays(7),
            _ => null
        };
    }

    public static bool IsSyncDue(ErpConnection connection, DateTime utcNow)
    {
        if (!connection.IsActive || connection.Schedule == ImportSchedule.Manual)
            return false;

        if (connection.LastSyncAt is null)
            return true;

        var next = CalculateNextSync(connection, connection.LastSyncAt.Value);
        return next is null || utcNow >= next;
    }
}
