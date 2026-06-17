using ForensicPlatform.Application.Features.Dashboard.Queries;
using ForensicPlatform.Domain.Entities;
using ForensicPlatform.Domain.Entities.Integration;
using Microsoft.EntityFrameworkCore;

namespace ForensicPlatform.Infrastructure.Persistence;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : DbContext(options), IApplicationDbContext
{
    public DbSet<Tenant> Tenants => Set<Tenant>();
    public DbSet<ApplicationUser> Users => Set<ApplicationUser>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<UserRole> UserRoles => Set<UserRole>();
    public DbSet<Permission> Permissions => Set<Permission>();
    public DbSet<RolePermission> RolePermissions => Set<RolePermission>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<Vendor> Vendors => Set<Vendor>();
    public DbSet<PurchaseOrder> PurchaseOrders => Set<PurchaseOrder>();
    public DbSet<Budget> Budgets => Set<Budget>();
    public DbSet<Employee> Employees => Set<Employee>();
    public DbSet<PayrollRecord> PayrollRecords => Set<PayrollRecord>();
    public DbSet<ForensicAlert> Alerts => Set<ForensicAlert>();
    public DbSet<InvestigationCase> Cases => Set<InvestigationCase>();
    public DbSet<CaseNote> CaseNotes => Set<CaseNote>();
    public DbSet<CaseAttachment> CaseAttachments => Set<CaseAttachment>();
    public DbSet<ErpConnection> ErpConnections => Set<ErpConnection>();
    public DbSet<ImportJob> ImportJobs => Set<ImportJob>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<TransactionFlag> TransactionFlags => Set<TransactionFlag>();
    public DbSet<PosTransaction> PosTransactions => Set<PosTransaction>();
    public DbSet<PosFraudAlert> PosFraudAlerts => Set<PosFraudAlert>();
    public DbSet<PosStoreSettings> PosStoreSettings => Set<PosStoreSettings>();
    public DbSet<PosCashierLogin> PosCashierLogins => Set<PosCashierLogin>();
    public DbSet<AnalyticsRun> AnalyticsRuns => Set<AnalyticsRun>();
    public DbSet<OdbcConnectionProfile> OdbcConnectionProfiles => Set<OdbcConnectionProfile>();
    public DbSet<TableMapping> TableMappings => Set<TableMapping>();
    public DbSet<SyncScheduleConfig> SyncScheduleConfigs => Set<SyncScheduleConfig>();
    public DbSet<SyncJobRun> SyncJobRuns => Set<SyncJobRun>();
    public DbSet<IntegrationHealthSnapshot> IntegrationHealthSnapshots => Set<IntegrationHealthSnapshot>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);
        base.OnModelCreating(modelBuilder);
    }
}
