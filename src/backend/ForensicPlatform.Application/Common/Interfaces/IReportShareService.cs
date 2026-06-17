using ForensicPlatform.Application.DTOs.Reports;
using ForensicPlatform.Domain.Enums;

namespace ForensicPlatform.Application.Common.Interfaces;

public interface IReportShareService
{
    Task<(ShareReportResultDto? Result, string? Error)> ShareAsync(
        Guid tenantId,
        Guid actorUserId,
        ReportType reportType,
        ReportFormat format,
        IReadOnlyList<Guid> userIds,
        string? message,
        CancellationToken cancellationToken = default);
}
