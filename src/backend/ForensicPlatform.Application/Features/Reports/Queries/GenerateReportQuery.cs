using ForensicPlatform.Application.Common;
using ForensicPlatform.Application.Common.Interfaces;
using ForensicPlatform.Domain.Enums;
using ForensicPlatform.Domain.Interfaces;
using MediatR;

namespace ForensicPlatform.Application.Features.Reports.Queries;

public record GenerateReportQuery(ReportType ReportType, ReportFormat Format) : IRequest<ReportGenerationResult>;

public class GenerateReportQueryHandler(IReportService reportService, ICurrentUserService currentUser)
    : IRequestHandler<GenerateReportQuery, ReportGenerationResult>
{
    public async Task<ReportGenerationResult> Handle(GenerateReportQuery request, CancellationToken cancellationToken)
    {
        if (currentUser.TenantId is null)
            throw new UnauthorizedAccessException("Tenant context is required.");

        return await reportService.GenerateAsync(
            currentUser.TenantId.Value,
            request.ReportType,
            request.Format,
            cancellationToken);
    }
}

public record ListReportsQuery : IRequest<ApiResponse<IReadOnlyList<ReportDefinitionDto>>>;

public class ListReportsQueryHandler(IReportService reportService)
    : IRequestHandler<ListReportsQuery, ApiResponse<IReadOnlyList<ReportDefinitionDto>>>
{
    public Task<ApiResponse<IReadOnlyList<ReportDefinitionDto>>> Handle(ListReportsQuery request, CancellationToken cancellationToken) =>
        Task.FromResult(ApiResponse<IReadOnlyList<ReportDefinitionDto>>.Ok(reportService.GetAvailableReports()));
}
