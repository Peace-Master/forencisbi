namespace ForensicPlatform.Application.Common.Interfaces;

public interface IThesisDataImporter
{
    Task<ThesisImportResult> ImportAsync(Guid tenantId, string dataDirectory, bool clearExisting = true, CancellationToken cancellationToken = default);
}

public record ThesisImportResult(
    int Payments,
    int Vendors,
    int PurchaseOrders,
    int Budgets,
    int Employees,
    AutoAnalyticsResult? Analytics = null);
