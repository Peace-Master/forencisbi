using ForensicPlatform.Application.Common.Interfaces;
using ForensicPlatform.Domain.Entities;
using ForensicPlatform.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace ForensicPlatform.Infrastructure.Persistence.Seed;

public interface IDemoDataSeeder
{
    Task<DemoDataSeedResult> EnsureDemoDataAsync(CancellationToken cancellationToken = default);
    Task<DemoDataSeedResult> LoadDemoDataAsync(Guid tenantId, bool force = false, CancellationToken cancellationToken = default);
}

public record DemoDataSeedResult(
    bool Loaded,
    string Message,
    ThesisImportResult? Import = null,
    int ErpConnectionsCreated = 0,
    int InvestigationCasesCreated = 0);

public class DemoDataSeeder(
    ApplicationDbContext db,
    IThesisDataImporter thesisImporter,
    IConfiguration configuration,
    ILogger<DemoDataSeeder> logger) : IDemoDataSeeder
{
    public async Task<DemoDataSeedResult> EnsureDemoDataAsync(CancellationToken cancellationToken = default)
    {
        var tenant = await db.Tenants.FirstOrDefaultAsync(t => t.Code == "DEMO-MUN", cancellationToken);
        if (tenant is null)
            return new DemoDataSeedResult(false, "Demo tenant not found.");

        var enriched = await EnrichInvestigationCasesAsync(tenant.Id, cancellationToken);
        if (enriched > 0)
            return new DemoDataSeedResult(true, $"Enriched {enriched} investigation cases with flagged reports and comments.");

        return new DemoDataSeedResult(false, "Load demo data from Settings when you want sample transactions and cases.");
    }

    public async Task<DemoDataSeedResult> LoadDemoDataAsync(Guid tenantId, bool force = false, CancellationToken cancellationToken = default)
    {
        var hasPayments = await db.Payments.AnyAsync(p => p.TenantId == tenantId, cancellationToken);
        if (hasPayments && !force)
            return new DemoDataSeedResult(false, "Demo data already exists. Use force reload to replace it.");

        if (force)
            await ClearDemoDataAsync(tenantId, cancellationToken);

        var dataDir = ResolveThesisDataDirectory(configuration);
        if (!Directory.Exists(dataDir))
            return new DemoDataSeedResult(false, $"Thesis demo data directory not found: {dataDir}");

        logger.LogInformation("Loading Ruwa Local Board demo dataset for tenant {TenantId}", tenantId);
        var import = await thesisImporter.ImportAsync(tenantId, dataDir, clearExisting: true, cancellationToken);
        var casesCreated = await SeedDemoInvestigationsAsync(tenantId, cancellationToken);

        return new DemoDataSeedResult(
            true,
            "Demo dataset loaded: Ruwa Local Board thesis pilot with forensic findings. Add data sources manually under ERP Connections.",
            import,
            ErpConnectionsCreated: 0,
            casesCreated);
    }

    private async Task ClearDemoDataAsync(Guid tenantId, CancellationToken cancellationToken)
    {
        await db.Alerts.Where(a => a.TenantId == tenantId).ExecuteDeleteAsync(cancellationToken);
        await db.Set<TransactionFlag>().Where(f => f.TenantId == tenantId).ExecuteDeleteAsync(cancellationToken);
        await db.CaseNotes.Where(n => n.TenantId == tenantId).ExecuteDeleteAsync(cancellationToken);
        await db.Cases.Where(c => c.TenantId == tenantId).ExecuteDeleteAsync(cancellationToken);
        await db.AnalyticsRuns.Where(r => r.TenantId == tenantId).ExecuteDeleteAsync(cancellationToken);
        await db.ImportJobs.Where(j => j.TenantId == tenantId).ExecuteDeleteAsync(cancellationToken);

        var connectionIds = await db.ErpConnections.Where(c => c.TenantId == tenantId).Select(c => c.Id).ToListAsync(cancellationToken);
        foreach (var connectionId in connectionIds)
        {
            try
            {
                await db.Set<Domain.Entities.Integration.SyncJobRun>().Where(j => j.ErpConnectionId == connectionId).ExecuteDeleteAsync(cancellationToken);
                await db.Set<Domain.Entities.Integration.TableMapping>().Where(m => m.ErpConnectionId == connectionId).ExecuteDeleteAsync(cancellationToken);
                await db.Set<Domain.Entities.Integration.SyncScheduleConfig>().Where(s => s.ErpConnectionId == connectionId).ExecuteDeleteAsync(cancellationToken);
                await db.Set<Domain.Entities.Integration.IntegrationHealthSnapshot>().Where(h => h.ErpConnectionId == connectionId).ExecuteDeleteAsync(cancellationToken);
                await db.Set<Domain.Entities.Integration.OdbcConnectionProfile>().Where(p => p.ErpConnectionId == connectionId).ExecuteDeleteAsync(cancellationToken);
            }
            catch
            {
                // Promun integration tables may not exist in older SQLite databases.
            }
        }

        await db.ErpConnections.Where(c => c.TenantId == tenantId).ExecuteDeleteAsync(cancellationToken);
        await db.Payments.Where(p => p.TenantId == tenantId).ExecuteDeleteAsync(cancellationToken);
        await db.PurchaseOrders.Where(p => p.TenantId == tenantId).ExecuteDeleteAsync(cancellationToken);
        await db.Budgets.Where(b => b.TenantId == tenantId).ExecuteDeleteAsync(cancellationToken);
        await db.Employees.Where(e => e.TenantId == tenantId).ExecuteDeleteAsync(cancellationToken);
        await db.Vendors.Where(v => v.TenantId == tenantId).ExecuteDeleteAsync(cancellationToken);
    }

    private async Task<int> SeedDemoInvestigationsAsync(Guid tenantId, CancellationToken cancellationToken)
    {
        if (await db.Cases.AnyAsync(c => c.TenantId == tenantId, cancellationToken))
            return await EnrichInvestigationCasesAsync(tenantId, cancellationToken);

        var adminUserId = await db.Users
            .Where(u => u.TenantId == tenantId && !u.IsDeleted)
            .Select(u => u.Id)
            .FirstOrDefaultAsync(cancellationToken);

        var caseDefinitions = new[]
        {
            new InvestigationSeedDefinition(
                "Payroll fraud – ghost worker review",
                "Investigate inactive employee receiving salary and duplicate bank accounts.",
                AnalyticsEngineType.PayrollFraud,
                CaseStatus.UnderInvestigation,
                "Inactive employee EMP-2041 received 3 salary payments totalling USD 4,820 while marked inactive. Duplicate bank account detected on EMP-1187 and EMP-2041.",
                "Suspend payroll processing for flagged accounts, verify HR termination records, and recover overpayments.",
                [
                    "Initial review confirms salary run continued after employee deactivation date.",
                    "Finance flagged duplicate bank account shared across two employee records.",
                    "Awaiting HR confirmation on termination paperwork before escalation."
                ]),
            new InvestigationSeedDefinition(
                "Segregation of duties breach",
                "Review payments where initiator and approver are the same user.",
                AnalyticsEngineType.SegregationOfDuties,
                CaseStatus.Open,
                "58 payments were initiated and approved by the same user, breaching Ruwa Local Board SoD policy.",
                "Reassign approval workflow, review affected vouchers, and implement dual-control for payments above threshold.",
                [
                    "SoD engine identified 58 self-approved payments in Q1 expenditure.",
                    "Internal audit requested transaction listing for interviews with responsible officers."
                ]),
            new InvestigationSeedDefinition(
                "Vendor concentration & suspended suppliers",
                "Assess spend concentration and payments to suspended vendors.",
                AnalyticsEngineType.VendorRisk,
                CaseStatus.Open,
                "Three vendors account for ~38% of spend. Seven suspended vendors received active payments totalling USD 12,400.",
                "Validate vendor master data, block suspended suppliers, and review procurement approvals for Norton/Ruwa vendors.",
                [
                    "Vendor risk report shows high concentration with Norton Building Supplies and Ruwa General Traders.",
                    "Payments to suspended vendors require immediate stop-payment instruction."
                ])
        };

        var created = 0;
        for (var i = 0; i < caseDefinitions.Length; i++)
        {
            var definition = caseDefinitions[i];
            var investigation = new InvestigationCase
            {
                TenantId = tenantId,
                CaseNumber = $"CASE-2026-{1001 + i}",
                Title = definition.Title,
                Description = definition.Description,
                Status = definition.Status,
                Priority = AlertSeverity.Critical,
                Findings = definition.Findings,
                Recommendations = definition.Recommendations,
                CreatedByUserId = adminUserId == Guid.Empty ? null : adminUserId
            };
            db.Cases.Add(investigation);
            await db.SaveChangesAsync(cancellationToken);

            await LinkAlertsToCaseAsync(tenantId, investigation.Id, definition.EngineType, cancellationToken);
            await AddCaseNotesAsync(tenantId, investigation.Id, adminUserId, definition.Comments, cancellationToken);
            created++;
        }

        await db.SaveChangesAsync(cancellationToken);
        return created;
    }

    private async Task<int> EnrichInvestigationCasesAsync(Guid tenantId, CancellationToken cancellationToken)
    {
        if (await db.CaseNotes.AnyAsync(n => n.TenantId == tenantId, cancellationToken))
            return 0;

        var adminUserId = await db.Users
            .Where(u => u.TenantId == tenantId && !u.IsDeleted)
            .Select(u => u.Id)
            .FirstOrDefaultAsync(cancellationToken);

        var cases = await db.Cases.Where(c => c.TenantId == tenantId && !c.IsDeleted).ToListAsync(cancellationToken);
        var engineByTitle = new Dictionary<string, AnalyticsEngineType>(StringComparer.OrdinalIgnoreCase)
        {
            ["Payroll fraud"] = AnalyticsEngineType.PayrollFraud,
            ["Segregation of duties"] = AnalyticsEngineType.SegregationOfDuties,
            ["Vendor concentration"] = AnalyticsEngineType.VendorRisk
        };

        foreach (var investigation in cases)
        {
            var engine = engineByTitle.FirstOrDefault(kvp => investigation.Title.Contains(kvp.Key, StringComparison.OrdinalIgnoreCase)).Value;
            if (engine != default)
                await LinkAlertsToCaseAsync(tenantId, investigation.Id, engine, cancellationToken);

            if (string.IsNullOrWhiteSpace(investigation.Findings))
                investigation.Findings = "Derived from flagged forensic analytics alerts.";

            await AddCaseNotesAsync(tenantId, investigation.Id, adminUserId, [
                $"Case opened from automated forensic alert triage on {DateTime.UtcNow:yyyy-MM-dd}.",
                "Investigator assigned to validate flagged transactions and supporting documents."
            ], cancellationToken);
        }

        await db.SaveChangesAsync(cancellationToken);
        return cases.Count;
    }

    private async Task LinkAlertsToCaseAsync(Guid tenantId, Guid caseId, AnalyticsEngineType engineType, CancellationToken cancellationToken)
    {
        var alerts = await db.Alerts
            .Where(a => a.TenantId == tenantId && !a.IsDeleted && a.EngineType == engineType)
            .OrderByDescending(a => a.Severity)
            .ThenByDescending(a => a.CreatedAt)
            .Take(8)
            .ToListAsync(cancellationToken);

        foreach (var alert in alerts)
        {
            alert.InvestigationCaseId = caseId;
            alert.IsAcknowledged = true;
        }
    }

    private async Task AddCaseNotesAsync(Guid tenantId, Guid caseId, Guid authorUserId, IEnumerable<string> comments, CancellationToken cancellationToken)
    {
        if (authorUserId == Guid.Empty)
            authorUserId = tenantId;

        foreach (var comment in comments)
        {
            db.CaseNotes.Add(new CaseNote
            {
                TenantId = tenantId,
                CaseId = caseId,
                AuthorUserId = authorUserId,
                Content = comment
            });
        }

        await Task.CompletedTask;
    }

    private sealed record InvestigationSeedDefinition(
        string Title,
        string Description,
        AnalyticsEngineType EngineType,
        CaseStatus Status,
        string Findings,
        string Recommendations,
        string[] Comments);

    private static string ResolveThesisDataDirectory(IConfiguration configuration)
    {
        var configured = configuration["ThesisData:Directory"];
        if (!string.IsNullOrWhiteSpace(configured) && Directory.Exists(configured))
            return Path.GetFullPath(configured);

        var candidates = new[]
        {
            Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), "..", "..", "..", "data", "thesis")),
            Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), "..", "..", "..", "..", "data", "thesis")),
            @"C:\Users\Admin\Documents\forencic\data\thesis"
        };

        return candidates.FirstOrDefault(Directory.Exists) ?? candidates[^1];
    }
}
