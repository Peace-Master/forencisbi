using ForensicPlatform.Domain.Entities;
using ForensicPlatform.Domain.Enums;

namespace ForensicPlatform.Application.Common.Interfaces;

public record AnalyticsReportDeliveryResult(
    Guid ReportId,
    string FileName,
    int RecipientCount,
    int FindingCount);

public interface IAnalyticsReportService
{
    Task<AnalyticsReportDeliveryResult?> DeliverRunReportAsync(
        Guid tenantId,
        Guid runId,
        AnalyticsEngineType engineType,
        IReadOnlyList<ForensicAlert> alerts,
        string trigger,
        CancellationToken cancellationToken = default);

    Task<AnalyticsReportDeliveryResult?> DeliverBatchReportAsync(
        Guid tenantId,
        IReadOnlyList<ForensicAlert> alerts,
        string trigger,
        CancellationToken cancellationToken = default);

    Task<(byte[] Content, string ContentType, string FileName)?> GetStoredReportAsync(
        Guid tenantId,
        Guid reportId,
        CancellationToken cancellationToken = default);
}
