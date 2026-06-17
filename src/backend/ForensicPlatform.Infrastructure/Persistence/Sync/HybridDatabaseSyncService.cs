using ForensicPlatform.Application.Common.Interfaces;
using ForensicPlatform.Domain.Common;
using ForensicPlatform.Domain.Entities;
using ForensicPlatform.Domain.Entities.Integration;
using ForensicPlatform.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace ForensicPlatform.Infrastructure.Persistence.Sync;

public class HybridDatabaseSyncService(
    IConfiguration configuration,
    ILogger<HybridDatabaseSyncService> logger)
{
    public async Task SyncLocalToRemoteAsync(CancellationToken cancellationToken = default)
    {
        if (!DatabaseConnectionFactory.IsRemoteConfigured(configuration))
        {
            logger.LogWarning("Remote database not configured; skipping hybrid sync.");
            return;
        }

        await using var local = DatabaseConnectionFactory.CreateLocalContext(configuration);
        await using var remote = DatabaseConnectionFactory.CreateRemoteContext(configuration);

        await remote.Database.MigrateAsync(cancellationToken);

        await UpsertAsync(local.Tenants, remote, cancellationToken);
        await UpsertAsync(local.Roles, remote, cancellationToken);
        await UpsertAsync(local.Permissions, remote, cancellationToken);
        await UpsertAsync(local.Users, remote, cancellationToken);
        await UpsertAsync(local.UserRoles, remote, cancellationToken);
        await UpsertAsync(local.RolePermissions, remote, cancellationToken);
        await UpsertAsync(local.Vendors, remote, cancellationToken);
        await UpsertAsync(local.Employees, remote, cancellationToken);
        await UpsertAsync(local.Budgets, remote, cancellationToken);
        await UpsertAsync(local.Payments, remote, cancellationToken);
        await UpsertAsync(local.PurchaseOrders, remote, cancellationToken);
        await UpsertAsync(local.Alerts, remote, cancellationToken);
        await UpsertAsync(local.Cases, remote, cancellationToken);
        await UpsertAsync(local.ErpConnections, remote, cancellationToken);
        await UpsertAsync(local.ImportJobs, remote, cancellationToken);
        await UpsertAsync(local.AnalyticsRuns, remote, cancellationToken);
        await UpsertAsync(local.Set<TransactionFlag>(), remote, cancellationToken);
        await UpsertAsync(local.PosTransactions, remote, cancellationToken);
        await UpsertAsync(local.PosFraudAlerts, remote, cancellationToken);
        await UpsertAsync(local.AuditLogs, remote, cancellationToken);

        await remote.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Hybrid database sync completed (local SQLite → Supabase).");
    }

    private static async Task UpsertAsync<TEntity>(
        DbSet<TEntity> source,
        ApplicationDbContext remote,
        CancellationToken cancellationToken) where TEntity : BaseEntity
    {
        var items = await source.IgnoreQueryFilters().AsNoTracking().ToListAsync(cancellationToken);
        if (items.Count == 0) return;

        var target = remote.Set<TEntity>();
        foreach (var item in items)
        {
            var existing = await target.IgnoreQueryFilters()
                .FirstOrDefaultAsync(e => e.Id == item.Id, cancellationToken);
            if (existing is null)
                target.Add(item);
            else
                remote.Entry(existing).CurrentValues.SetValues(item);
        }
    }
}
