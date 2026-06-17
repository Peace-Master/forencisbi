using ForensicPlatform.Domain.Enums;

namespace ForensicPlatform.Application.DTOs.Reports;

public record ShareReportRequestDto(
    IReadOnlyList<Guid> UserIds,
    ReportFormat Format = ReportFormat.Pdf,
    string? Message = null);

public record ShareReportResultDto(
    int SentCount,
    IReadOnlyList<string> RecipientEmails,
    string ReportName);
