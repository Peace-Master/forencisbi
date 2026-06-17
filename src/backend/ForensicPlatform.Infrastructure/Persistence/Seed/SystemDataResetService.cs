using ForensicPlatform.Application.Common.Interfaces;
using ForensicPlatform.Domain.Entities;
using ForensicPlatform.Domain.Entities.Integration;
using ForensicPlatform.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace ForensicPlatform.Infrastructure.Persistence.Seed;

public class SystemDataResetService(ApplicationDbContext db, ILogger<SystemDataResetService> logger)
    : ISystemDataResetService
{
    public async Task<SystemDataResetResult> ResetOperationalDataAsync(
        Guid? tenantId = null,
        CancellationToken cancellationToken = default)
    {
        var counts = new Dictionary<string, int>();
        var tenantIds = tenantId.HasValue
            ? [tenantId.Value]
            : await db.Tenants.Select(t => t.Id).ToListAsync(cancellationToken);

        if (tenantIds.Count == 0)
            return new SystemDataResetResult(false, "No tenants found.", counts);

        foreach (var id in tenantIds)
            await ClearTenantOperationalDataAsync(id, counts, cancellationToken);

        logger.LogWarning(
            "Operational data reset completed for {TenantCount} tenant(s). Users and roles preserved.",
            tenantIds.Count);

        return new SystemDataResetResult(
            true,
            "All operational data removed. Default users, roles, and tenant settings were preserved.",
            counts);
    }

    private async Task ClearTenantOperationalDataAsync(
        Guid tenantId,
        Dictionary<string, int> counts,
        CancellationToken cancellationToken)
    {
        counts["posFraudAlerts"] = await db.PosFraudAlerts
            .Where(a => a.TenantId == tenantId)
            .ExecuteDeleteAsync(cancellationToken);

        counts["posTransactions"] = await db.PosTransactions
            .Where(t => t.TenantId == tenantId)
            .ExecuteDeleteAsync(cancellationToken);

        counts["posCashierLogins"] = await db.PosCashierLogins
            .Where(l => l.TenantId == tenantId)
            .ExecuteDeleteAsync(cancellationToken);

        counts["posStoreSettings"] = await db.PosStoreSettings
            .Where(s => s.TenantId == tenantId)
            .ExecuteDeleteAsync(cancellationToken);

        counts["transactionFlags"] = await db.TransactionFlags
            .Where(f => f.TenantId == tenantId)
            .ExecuteDeleteAsync(cancellationToken);

        counts["caseAttachments"] = await db.CaseAttachments
            .Where(a => a.TenantId == tenantId)
            .ExecuteDeleteAsync(cancellationToken);

        counts["caseNotes"] = await db.CaseNotes
            .Where(n => n.TenantId == tenantId)
            .ExecuteDeleteAsync(cancellationToken);

        counts["alerts"] = await db.Alerts
            .Where(a => a.TenantId == tenantId)
            .ExecuteDeleteAsync(cancellationToken);

        counts["cases"] = await db.Cases
            .Where(c => c.TenantId == tenantId)
            .ExecuteDeleteAsync(cancellationToken);

        counts["analyticsRuns"] = await db.AnalyticsRuns
            .Where(r => r.TenantId == tenantId)
            .ExecuteDeleteAsync(cancellationToken);

        counts["importJobs"] = await db.ImportJobs
            .Where(j => j.TenantId == tenantId)
            .ExecuteDeleteAsync(cancellationToken);

        counts["auditLogs"] = await db.AuditLogs
            .Where(l => l.TenantId == tenantId)
            .ExecuteDeleteAsync(cancellationToken);

        counts["payrollRecords"] = await db.PayrollRecords
            .Where(p => p.TenantId == tenantId)
            .ExecuteDeleteAsync(cancellationToken);

        var connectionIds = await db.ErpConnections
            .Where(c => c.TenantId == tenantId)
            .Select(c => c.Id)
            .ToListAsync(cancellationToken);

        foreach (var connectionId in connectionIds)
        {
            try
            {
                await db.Set<SyncJobRun>().Where(j => j.ErpConnectionId == connectionId).ExecuteDeleteAsync(cancellationToken);
                await db.Set<TableMapping>().Where(m => m.ErpConnectionId == connectionId).ExecuteDeleteAsync(cancellationToken);
                await db.Set<SyncScheduleConfig>().Where(s => s.ErpConnectionId == connectionId).ExecuteDeleteAsync(cancellationToken);
                await db.Set<IntegrationHealthSnapshot>().Where(h => h.ErpConnectionId == connectionId).ExecuteDeleteAsync(cancellationToken);
                await db.Set<OdbcConnectionProfile>().Where(p => p.ErpConnectionId == connectionId).ExecuteDeleteAsync(cancellationToken);
            }
            catch
            {
                // Integration tables may not exist in older SQLite databases.
            }
        }

        counts["erpConnections"] = await db.ErpConnections
            .Where(c => c.TenantId == tenantId)
            .ExecuteDeleteAsync(cancellationToken);

        counts["payments"] = await db.Payments
            .Where(p => p.TenantId == tenantId)
            .ExecuteDeleteAsync(cancellationToken);

        counts["purchaseOrders"] = await db.PurchaseOrders
            .Where(p => p.TenantId == tenantId)
            .ExecuteDeleteAsync(cancellationToken);

        counts["budgets"] = await db.Budgets
            .Where(b => b.TenantId == tenantId)
            .ExecuteDeleteAsync(cancellationToken);

        counts["employees"] = await db.Employees
            .Where(e => e.TenantId == tenantId)
            .ExecuteDeleteAsync(cancellationToken);

        counts["vendors"] = await db.Vendors
            .Where(v => v.TenantId == tenantId)
            .ExecuteDeleteAsync(cancellationToken);

        var userIds = await db.Users
            .Where(u => u.TenantId == tenantId)
            .Select(u => u.Id)
            .ToListAsync(cancellationToken);

        counts["refreshTokens"] = await db.RefreshTokens
            .Where(r => userIds.Contains(r.UserId))
            .ExecuteDeleteAsync(cancellationToken);
    }
}
