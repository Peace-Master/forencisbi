using ForensicPlatform.Application.Common;
using ForensicPlatform.Application.DTOs.Dashboard;
using ForensicPlatform.Domain.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace ForensicPlatform.Application.Features.Dashboard.Queries;

public record GetDashboardQuery(Guid TenantId, string Role) : IRequest<ApiResponse<DashboardDto>>;

public class GetDashboardQueryHandler(IApplicationDbContext db) : IRequestHandler<GetDashboardQuery, ApiResponse<DashboardDto>>
{
    public async Task<ApiResponse<DashboardDto>> Handle(GetDashboardQuery request, CancellationToken cancellationToken)
    {
        var tenantId = request.TenantId;

        if (!await DataSourceReadiness.HasActiveDataSourceAsync(db, tenantId, cancellationToken))
        {
            return ApiResponse<DashboardDto>.Ok(new DashboardDto
            {
                HasDataSource = false,
                ComplianceScore = 0
            });
        }

        var totalPayments = await db.Payments.CountAsync(p => p.TenantId == tenantId && !p.IsDeleted, cancellationToken);
        var activeAlerts = await db.Alerts.CountAsync(a => a.TenantId == tenantId && !a.IsResolved && !a.IsDeleted, cancellationToken);
        var openCases = await db.Cases.CountAsync(c => c.TenantId == tenantId && c.Status != Domain.Enums.CaseStatus.Closed && !c.IsDeleted, cancellationToken);
        var criticalAlerts = await db.Alerts.CountAsync(a => a.TenantId == tenantId && a.Severity == Domain.Enums.AlertSeverity.Critical && !a.IsResolved, cancellationToken);
        var duplicatePayments = await db.Alerts.CountAsync(a => a.TenantId == tenantId && a.EngineType == Domain.Enums.AnalyticsEngineType.DuplicatePayment && !a.IsResolved, cancellationToken);
        var sodViolations = await db.Alerts.CountAsync(a => a.TenantId == tenantId && a.EngineType == Domain.Enums.AnalyticsEngineType.SegregationOfDuties && !a.IsResolved, cancellationToken);
        var totalSpend = (decimal)await db.Payments.Where(p => p.TenantId == tenantId && !p.IsDeleted).SumAsync(p => (double)p.Amount, cancellationToken);
        var budgetAllocated = (decimal)await db.Budgets.Where(b => b.TenantId == tenantId && !b.IsDeleted).SumAsync(b => (double)b.AllocatedAmount, cancellationToken);
        var budgetSpent = (decimal)await db.Budgets.Where(b => b.TenantId == tenantId && !b.IsDeleted).SumAsync(b => (double)b.SpentAmount, cancellationToken);

        var complianceScore = CalculateComplianceScore(activeAlerts, openCases, criticalAlerts, totalPayments);

        var dto = new DashboardDto
        {
            HasDataSource = true,
            TotalTransactions = totalPayments,
            ActiveAlerts = activeAlerts,
            OpenCases = openCases,
            CriticalAlerts = criticalAlerts,
            DuplicatePayments = duplicatePayments,
            SodViolations = sodViolations,
            TotalExpenditure = totalSpend,
            BudgetAllocated = budgetAllocated,
            BudgetSpent = budgetSpent,
            ComplianceScore = complianceScore,
            RecentAlerts = await db.Alerts
                .Where(a => a.TenantId == tenantId && !a.IsDeleted)
                .OrderByDescending(a => a.CreatedAt)
                .Take(10)
                .Select(a => new AlertSummaryDto(a.Id, a.Title, a.Severity.ToString(), a.EngineType.ToString(), a.CreatedAt))
                .ToListAsync(cancellationToken)
        };

        return ApiResponse<DashboardDto>.Ok(dto);
    }

    private static decimal CalculateComplianceScore(int alerts, int cases, int critical, int transactions)
    {
        if (transactions == 0) return 100m;
        var penalty = (alerts * 0.5m) + (cases * 1.5m) + (critical * 3m);
        var score = 100m - (penalty / transactions * 100m);
        return Math.Max(0, Math.Min(100, Math.Round(score, 2)));
    }
}

public interface IApplicationDbContext
{
    DbSet<Domain.Entities.Payment> Payments { get; }
    DbSet<Domain.Entities.Vendor> Vendors { get; }
    DbSet<Domain.Entities.ForensicAlert> Alerts { get; }
    DbSet<Domain.Entities.InvestigationCase> Cases { get; }
    DbSet<Domain.Entities.Budget> Budgets { get; }
    DbSet<Domain.Entities.ApplicationUser> Users { get; }
    DbSet<Domain.Entities.Tenant> Tenants { get; }
    DbSet<Domain.Entities.ErpConnection> ErpConnections { get; }
    DbSet<Domain.Entities.PosTransaction> PosTransactions { get; }
    DbSet<Domain.Entities.PosFraudAlert> PosFraudAlerts { get; }
    DbSet<Domain.Entities.PosStoreSettings> PosStoreSettings { get; }
    DbSet<Domain.Entities.PosCashierLogin> PosCashierLogins { get; }
    DbSet<Domain.Entities.AnalyticsRun> AnalyticsRuns { get; }
    DbSet<Domain.Entities.PurchaseOrder> PurchaseOrders { get; }
    DbSet<Domain.Entities.Employee> Employees { get; }
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
