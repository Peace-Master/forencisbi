using System.Net.Http.Json;
using System.Text.Json;
using ForensicPlatform.Application.Common.Interfaces;
using ForensicPlatform.Domain.Enums;
using ForensicPlatform.Domain.Enums;
using ForensicPlatform.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace ForensicPlatform.Infrastructure.Services.Reports;

public class JasperReportService(
    IHttpClientFactory httpClientFactory,
    ApplicationDbContext db,
    ILogger<JasperReportService> logger) : IReportService
{
    private static readonly Dictionary<ReportType, ReportDefinitionDto> Definitions = new()
    {
        [ReportType.FraudReport] = new("fraud_report", "Fraud Report", "Forensic fraud alerts and anomalies", "fraud_report", ReportType.FraudReport),
        [ReportType.AuditReport] = new("audit_report", "Audit Report", "Audit trail and compliance activity", "audit_report", ReportType.AuditReport),
        [ReportType.VendorRiskReport] = new("vendor_risk_report", "Vendor Risk Report", "Supplier risk and concentration analysis", "vendor_risk_report", ReportType.VendorRiskReport),
        [ReportType.BudgetReport] = new("budget_report", "Budget Report", "Budget allocation and utilization", "budget_report", ReportType.BudgetReport),
        [ReportType.ProcurementComplianceReport] = new("procurement_compliance_report", "Procurement Compliance", "Purchase order compliance monitoring", "procurement_compliance_report", ReportType.ProcurementComplianceReport),
        [ReportType.SodComplianceReport] = new("sod_compliance_report", "SoD Compliance", "Segregation of duties violations", "sod_compliance_report", ReportType.SodComplianceReport),
        [ReportType.PayrollFraudReport] = new("payroll_fraud_report", "Payroll Fraud Report", "Payroll anomaly and fraud indicators", "payroll_fraud_report", ReportType.PayrollFraudReport),
        [ReportType.ExecutiveDashboard] = new("executive_dashboard", "Executive Dashboard", "Executive KPI summary", "executive_dashboard", ReportType.ExecutiveDashboard),
    };

    public IReadOnlyList<ReportDefinitionDto> GetAvailableReports() => Definitions.Values.ToList();

    public async Task<ReportGenerationResult> GenerateAsync(
        Guid tenantId,
        ReportType reportType,
        ReportFormat format,
        CancellationToken cancellationToken = default)
    {
        var definition = Definitions[reportType];
        var tenant = await db.Tenants.FirstOrDefaultAsync(t => t.Id == tenantId, cancellationToken)
            ?? throw new InvalidOperationException("Tenant not found.");

        var (headers, rows) = await LoadReportDataAsync(tenantId, reportType, cancellationToken);

        var request = new
        {
            template = definition.Template,
            format = MapFormat(format),
            parameters = new Dictionary<string, object>
            {
                ["REPORT_TITLE"] = definition.Name,
                ["TENANT_NAME"] = tenant.Name,
                ["GENERATED_AT"] = DateTime.UtcNow,
                ["COL1_HEADER"] = headers[0],
                ["COL2_HEADER"] = headers[1],
                ["COL3_HEADER"] = headers[2],
                ["COL4_HEADER"] = headers[3],
                ["COL5_HEADER"] = headers[4],
            },
            data = rows
        };

        try
        {
            var client = httpClientFactory.CreateClient("JasperReportService");
            var response = await client.PostAsJsonAsync("/api/v1/reports/generate", request, cancellationToken);
            response.EnsureSuccessStatusCode();

            var content = await response.Content.ReadAsByteArrayAsync(cancellationToken);
            var contentType = response.Content.Headers.ContentType?.MediaType ?? GetContentType(format);
            var fileName = $"{definition.Template}_{DateTime.UtcNow:yyyyMMdd}.{GetExtension(format)}";
            return new ReportGenerationResult(content, contentType, fileName);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Jasper service unavailable, generating fallback report for {ReportType}", reportType);
            return GenerateFallback(definition, tenant.Name, headers, rows, format);
        }
    }

    private async Task<(string[] Headers, List<Dictionary<string, string>> Rows)> LoadReportDataAsync(
        Guid tenantId, ReportType reportType, CancellationToken cancellationToken)
    {
        return reportType switch
        {
            ReportType.FraudReport or ReportType.AuditReport => await LoadAlertsAsync(tenantId, cancellationToken),
            ReportType.VendorRiskReport => await LoadVendorsAsync(tenantId, cancellationToken),
            ReportType.BudgetReport => await LoadBudgetsAsync(tenantId, cancellationToken),
            ReportType.ProcurementComplianceReport => await LoadPurchaseOrdersAsync(tenantId, cancellationToken),
            ReportType.SodComplianceReport => await LoadSodAlertsAsync(tenantId, cancellationToken),
            ReportType.PayrollFraudReport => await LoadPayrollAsync(tenantId, cancellationToken),
            ReportType.ExecutiveDashboard => await LoadExecutiveSummaryAsync(tenantId, cancellationToken),
            _ => (DefaultHeaders("A", "B", "C", "D", "E"), [])
        };
    }

    private async Task<(string[], List<Dictionary<string, string>>)> LoadAlertsAsync(Guid tenantId, CancellationToken ct)
    {
        var headers = new[] { "Title", "Severity", "Engine", "Risk Score", "Date" };
        var rows = await db.Alerts.Where(a => a.TenantId == tenantId && !a.IsDeleted)
            .OrderByDescending(a => a.CreatedAt).Take(100)
            .Select(a => new { a.Title, Severity = a.Severity.ToString(), Engine = a.EngineType.ToString(), a.RiskScore, a.CreatedAt })
            .ToListAsync(ct);
        return (headers, rows.Select(r => Row(r.Title, r.Severity, r.Engine, r.RiskScore?.ToString("F1") ?? "-", r.CreatedAt.ToString("yyyy-MM-dd"))).ToList());
    }

    private async Task<(string[], List<Dictionary<string, string>>)> LoadSodAlertsAsync(Guid tenantId, CancellationToken ct)
    {
        var headers = new[] { "Title", "Description", "Severity", "Risk Score", "Date" };
        var rows = await db.Alerts.Where(a => a.TenantId == tenantId && !a.IsDeleted && a.EngineType == AnalyticsEngineType.SegregationOfDuties)
            .OrderByDescending(a => a.CreatedAt).Take(100)
            .Select(a => new { a.Title, a.Description, Severity = a.Severity.ToString(), a.RiskScore, a.CreatedAt })
            .ToListAsync(ct);
        return (headers, rows.Select(r => Row(r.Title, Truncate(r.Description, 40), r.Severity, r.RiskScore?.ToString("F1") ?? "-", r.CreatedAt.ToString("yyyy-MM-dd"))).ToList());
    }

    private async Task<(string[], List<Dictionary<string, string>>)> LoadVendorsAsync(Guid tenantId, CancellationToken ct)
    {
        var headers = new[] { "Code", "Name", "Risk Score", "Blacklisted", "Related Party" };
        var rows = await db.Vendors.Where(v => v.TenantId == tenantId && !v.IsDeleted)
            .Select(v => new { v.VendorCode, v.Name, v.RiskScore, v.IsBlacklisted, v.IsRelatedParty })
            .ToListAsync(ct);
        return (headers, rows.Select(r => Row(r.VendorCode, r.Name, r.RiskScore?.ToString("F1") ?? "-", r.IsBlacklisted ? "Yes" : "No", r.IsRelatedParty ? "Yes" : "No")).ToList());
    }

    private async Task<(string[], List<Dictionary<string, string>>)> LoadBudgetsAsync(Guid tenantId, CancellationToken ct)
    {
        var headers = new[] { "Code", "Department", "Allocated", "Spent", "Utilization %" };
        var rows = await db.Budgets.Where(b => b.TenantId == tenantId && !b.IsDeleted)
            .Select(b => new { b.BudgetCode, b.Department, b.AllocatedAmount, b.SpentAmount })
            .ToListAsync(ct);
        return (headers, rows.Select(r =>
        {
            var util = r.AllocatedAmount > 0 ? (r.SpentAmount / r.AllocatedAmount * 100).ToString("F1") : "0";
            return Row(r.BudgetCode, r.Department, r.AllocatedAmount.ToString("N2"), r.SpentAmount.ToString("N2"), util);
        }).ToList());
    }

    private async Task<(string[], List<Dictionary<string, string>>)> LoadPurchaseOrdersAsync(Guid tenantId, CancellationToken ct)
    {
        var headers = new[] { "Order #", "Amount", "Status", "Department", "Date" };
        var rows = await db.PurchaseOrders.Where(p => p.TenantId == tenantId && !p.IsDeleted)
            .OrderByDescending(p => p.OrderDate).Take(100)
            .Select(p => new { p.OrderNumber, p.Amount, p.Status, p.Department, p.OrderDate })
            .ToListAsync(ct);
        return (headers, rows.Select(r => Row(r.OrderNumber, r.Amount.ToString("N2"), r.Status, r.Department ?? "-", r.OrderDate.ToString("yyyy-MM-dd"))).ToList());
    }

    private async Task<(string[], List<Dictionary<string, string>>)> LoadPayrollAsync(Guid tenantId, CancellationToken ct)
    {
        var headers = new[] { "Employee #", "Pay Period", "Gross Pay", "Net Pay", "Adjustment" };
        var rows = await db.PayrollRecords.Where(p => p.TenantId == tenantId && !p.IsDeleted)
            .OrderByDescending(p => p.PayPeriod).Take(100)
            .Join(db.Employees, p => p.EmployeeId, e => e.Id, (p, e) => new { e.EmployeeNumber, p.PayPeriod, p.GrossPay, p.NetPay, p.AdjustmentAmount })
            .ToListAsync(ct);
        return (headers, rows.Select(r => Row(r.EmployeeNumber, r.PayPeriod, r.GrossPay.ToString("N2"), r.NetPay.ToString("N2"), r.AdjustmentAmount?.ToString("N2") ?? "0")).ToList());
    }

    private async Task<(string[], List<Dictionary<string, string>>)> LoadExecutiveSummaryAsync(Guid tenantId, CancellationToken ct)
    {
        var headers = new[] { "Metric", "Value", "Category", "Status", "Notes" };
        var alertCount = await db.Alerts.CountAsync(a => a.TenantId == tenantId && !a.IsResolved && !a.IsDeleted, ct);
        var caseCount = await db.Cases.CountAsync(c => c.TenantId == tenantId && c.Status != CaseStatus.Closed && !c.IsDeleted, ct);
        var paymentTotal = (decimal)await db.Payments.Where(p => p.TenantId == tenantId && !p.IsDeleted).SumAsync(p => (double)p.Amount, ct);
        var budgetSpent = (decimal)await db.Budgets.Where(b => b.TenantId == tenantId && !b.IsDeleted).SumAsync(b => (double)b.SpentAmount, ct);

        var rows = new List<Dictionary<string, string>>
        {
            Row("Active Alerts", alertCount.ToString(), "Risk", alertCount > 10 ? "Attention" : "Normal", "Unresolved forensic alerts"),
            Row("Open Cases", caseCount.ToString(), "Investigation", caseCount > 5 ? "Attention" : "Normal", "Active investigations"),
            Row("Total Expenditure", paymentTotal.ToString("N2"), "Finance", "Info", "Monitored payments"),
            Row("Budget Spent", budgetSpent.ToString("N2"), "Finance", "Info", "Aggregate budget utilization"),
        };
        return (headers, rows);
    }

    private static ReportGenerationResult GenerateFallback(
        ReportDefinitionDto definition, string tenantName, string[] headers, List<Dictionary<string, string>> rows, ReportFormat format)
    {
        if (format == ReportFormat.Csv)
        {
            var csv = string.Join(",", headers) + "\n" +
                      string.Join("\n", rows.Select(r => string.Join(",", headers.Select((_, i) => $"\"{r[$"col{i + 1}"]}\""))));
            return new ReportGenerationResult(
                System.Text.Encoding.UTF8.GetBytes(csv),
                "text/csv",
                $"{definition.Template}_{DateTime.UtcNow:yyyyMMdd}.csv");
        }

        if (format == ReportFormat.Excel)
        {
            var tsv = string.Join("\t", headers) + "\n" +
                      string.Join("\n", rows.Select(r => string.Join("\t", Enumerable.Range(1, 5).Select(i => r[$"col{i}"]))));
            return new ReportGenerationResult(
                System.Text.Encoding.UTF8.GetBytes(tsv),
                "application/vnd.ms-excel",
                $"{definition.Template}_{DateTime.UtcNow:yyyyMMdd}.xls");
        }

        var text = $"{definition.Name}\nTenant: {tenantName}\nGenerated: {DateTime.UtcNow:u}\n\n" +
                   string.Join("\t", headers) + "\n" +
                   string.Join("\n", rows.Select(r => string.Join("\t", Enumerable.Range(1, 5).Select(i => r[$"col{i}"]))));
        var bytes = System.Text.Encoding.UTF8.GetBytes(text);
        return new ReportGenerationResult(bytes, "text/plain", $"{definition.Template}_{DateTime.UtcNow:yyyyMMdd}.txt");
    }

    private static Dictionary<string, string> Row(string c1, string c2, string c3, string c4, string c5) =>
        new() { ["col1"] = c1, ["col2"] = c2, ["col3"] = c3, ["col4"] = c4, ["col5"] = c5 };

    private static string[] DefaultHeaders(string a, string b, string c, string d, string e) => [a, b, c, d, e];
    private static string Truncate(string? s, int max) => string.IsNullOrEmpty(s) ? "-" : (s.Length <= max ? s : s[..max] + "...");
    private static string MapFormat(ReportFormat format) => format switch { ReportFormat.Pdf => "pdf", ReportFormat.Excel => "xlsx", ReportFormat.Csv => "csv", _ => "pdf" };
    private static string GetExtension(ReportFormat format) => format switch { ReportFormat.Pdf => "pdf", ReportFormat.Excel => "xlsx", ReportFormat.Csv => "csv", _ => "pdf" };
    private static string GetContentType(ReportFormat format) => format switch
    {
        ReportFormat.Pdf => "application/pdf",
        ReportFormat.Excel => "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
        ReportFormat.Csv => "text/csv",
        _ => "application/octet-stream"
    };
}
