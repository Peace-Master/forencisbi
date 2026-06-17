using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using ForensicPlatform.Application.Features.Dashboard.Queries;
using ForensicPlatform.Domain.Enums;
using ForensicPlatform.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace ForensicPlatform.Infrastructure.Services;

public class AnalyticsHttpService(
    IHttpClientFactory httpClientFactory,
    IApplicationDbContext db,
    ILogger<AnalyticsHttpService> logger) : IAnalyticsService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        PropertyNameCaseInsensitive = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };
    public async Task<AnalyticsRunResult> RunEngineAsync(Guid tenantId, AnalyticsEngineType engineType, CancellationToken cancellationToken = default)
    {
        var client = httpClientFactory.CreateClient("AnalyticsService");
        var data = await BuildEngineDataAsync(tenantId, engineType, cancellationToken);
        var payload = data.Select(row => row.ToDictionary(
            kvp => kvp.Key,
            kvp => kvp.Value switch
            {
                decimal d => (object)(double)d,
                DateTime dt => dt.ToString("O"),
                _ => kvp.Value
            })).ToList();
        var request = new { tenant_id = tenantId.ToString(), engine = engineType.ToString(), data = payload };

        try
        {
            var response = await client.PostAsJsonAsync("/api/v1/analytics/run", request, JsonOptions, cancellationToken);
            response.EnsureSuccessStatusCode();
            var result = await response.Content.ReadFromJsonAsync<AnalyticsApiResponse>(JsonOptions, cancellationToken);
            if (result is null)
                return new AnalyticsRunResult(0, "{}", []);

            var alerts = result.Findings.Select(f => new AlertFinding(
                f.Title, f.Description, f.Severity, f.EntityType, f.EntityId, f.RiskScore, f.MetadataJson)).ToList();

            return new AnalyticsRunResult(result.FindingsCount, result.SummaryJson ?? "{}", alerts);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Analytics service unavailable, running inline fallback for {Engine}", engineType);
            return RunInlineFallback(tenantId, engineType);
        }
    }

    private async Task<List<Dictionary<string, object?>>> BuildEngineDataAsync(
        Guid tenantId, AnalyticsEngineType engineType, CancellationToken cancellationToken)
    {
        switch (engineType)
        {
            case AnalyticsEngineType.BenfordsLaw:
            case AnalyticsEngineType.DuplicatePayment:
            case AnalyticsEngineType.AiRiskScoring:
            case AnalyticsEngineType.SegregationOfDuties:
                var payments = await db.Payments
                    .Where(p => p.TenantId == tenantId && !p.IsDeleted)
                    .ToListAsync(cancellationToken);
                return payments.Select(p => new Dictionary<string, object?>
                {
                    ["invoice_number"] = p.InvoiceNumber,
                    ["amount"] = p.Amount,
                    ["vendor_name"] = p.VendorName,
                    ["initiated_by"] = p.InitiatedBy,
                    ["approved_by"] = p.ApprovedBy,
                    ["user"] = p.InitiatedBy,
                    ["roles"] = new List<string>()
                }).ToList();

            case AnalyticsEngineType.OrderSplitting:
                var orders = await db.PurchaseOrders
                    .Where(o => o.TenantId == tenantId && !o.IsDeleted)
                    .Include(o => o.Vendor)
                    .ToListAsync(cancellationToken);
                return orders.Select(o => new Dictionary<string, object?>
                {
                    ["order_number"] = o.OrderNumber,
                    ["amount"] = o.Amount,
                    ["vendor_name"] = o.Vendor?.Name ?? "Unknown",
                    ["order_date"] = o.OrderDate
                }).ToList();

            case AnalyticsEngineType.VendorRisk:
                var vendors = await db.Vendors
                    .Where(v => v.TenantId == tenantId && !v.IsDeleted)
                    .Include(v => v.Payments)
                    .ToListAsync(cancellationToken);
                return vendors.Select(v => new Dictionary<string, object?>
                {
                    ["name"] = v.Name,
                    ["total_spend"] = v.Payments.Where(p => !p.IsDeleted).Sum(p => p.Amount),
                    ["is_blacklisted"] = v.IsBlacklisted,
                    ["is_suspended"] = v.IsSuspended,
                    ["is_related_party"] = v.IsRelatedParty
                }).ToList();

            case AnalyticsEngineType.PayrollFraud:
                var employees = await db.Employees
                    .Where(e => e.TenantId == tenantId && !e.IsDeleted)
                    .ToListAsync(cancellationToken);
                return employees.Select(e => new Dictionary<string, object?>
                {
                    ["employee_number"] = e.EmployeeNumber,
                    ["bank_account"] = e.BankAccount,
                    ["national_id"] = e.NationalId,
                    ["is_active"] = e.IsActive,
                    ["salary"] = e.Salary
                }).ToList();

            case AnalyticsEngineType.BudgetMonitoring:
                var budgets = await db.Budgets
                    .Where(b => b.TenantId == tenantId && !b.IsDeleted)
                    .ToListAsync(cancellationToken);
                return budgets.Select(b => new Dictionary<string, object?>
                {
                    ["department"] = b.Department,
                    ["allocated"] = b.AllocatedAmount,
                    ["spent"] = b.SpentAmount,
                    ["committed"] = b.CommittedAmount
                }).ToList();

            default:
                return [];
        }
    }

    private static AnalyticsRunResult RunInlineFallback(Guid tenantId, AnalyticsEngineType engineType)
    {
        var summary = JsonSerializer.Serialize(new { tenantId, engineType, mode = "fallback", timestamp = DateTime.UtcNow });
        return new AnalyticsRunResult(0, summary, []);
    }

    private record AnalyticsApiResponse(int FindingsCount, string? SummaryJson, List<FindingDto> Findings);
    private record FindingDto(string Title, string Description, string Severity, string? EntityType, Guid? EntityId, decimal? RiskScore, string? MetadataJson);
}
