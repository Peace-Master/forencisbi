using ForensicPlatform.Domain.Enums;

namespace ForensicPlatform.Application.Common.Interfaces;

public record ReportGenerationResult(byte[] Content, string ContentType, string FileName);

public interface IReportService
{
    Task<ReportGenerationResult> GenerateAsync(
        Guid tenantId,
        ReportType reportType,
        ReportFormat format,
        CancellationToken cancellationToken = default);

    IReadOnlyList<ReportDefinitionDto> GetAvailableReports();
}

public record ReportDefinitionDto(string Id, string Name, string Description, string Template, ReportType ReportType);
