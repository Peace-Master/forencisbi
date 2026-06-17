using ForensicPlatform.Application.Common;
using ForensicPlatform.Application.Common.Interfaces;
using ForensicPlatform.Application.Features.Dashboard.Queries;
using ForensicPlatform.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace ForensicPlatform.Application.Features.Analytics.Commands;

public record RunAllAnalyticsCommand(Guid TenantId) : IRequest<ApiResponse<AnalyticsResultDto>>;

public class RunAllAnalyticsCommandHandler(
    IMediator mediator,
    IApplicationDbContext db,
    IAnalyticsReportService analyticsReports,
    INotificationService notifications)
    : IRequestHandler<RunAllAnalyticsCommand, ApiResponse<AnalyticsResultDto>>
{
    public async Task<ApiResponse<AnalyticsResultDto>> Handle(
        RunAllAnalyticsCommand request,
        CancellationToken cancellationToken)
    {
        if (!await DataSourceReadiness.HasActiveDataSourceAsync(db, request.TenantId, cancellationToken))
        {
            return ApiResponse<AnalyticsResultDto>.Fail(
                "Connect and activate a data source before running analytics.");
        }

        var batchStarted = DateTime.UtcNow;
        var summaries = new Dictionary<string, int>();
        var totalFindings = 0;

        foreach (AnalyticsEngineType engine in Enum.GetValues<AnalyticsEngineType>())
        {
            var response = await mediator.Send(
                new RunAnalyticsCommand(request.TenantId, engine, SuppressEmail: true),
                cancellationToken);

            if (!response.Success || response.Data is null)
            {
                return ApiResponse<AnalyticsResultDto>.Fail(
                    response.Message ?? $"Analytics run failed for {engine}.");
            }

            summaries[engine.ToString()] = response.Data.FindingsCount;
            totalFindings += response.Data.FindingsCount;
        }

        var alerts = await db.Alerts
            .Where(a => a.TenantId == request.TenantId && !a.IsDeleted && a.CreatedAt >= batchStarted)
            .OrderByDescending(a => a.Severity)
            .ToListAsync(cancellationToken);

        if (alerts.Count > 0)
        {
            await notifications.SendAnalyticsSummaryAsync(request.TenantId, Guid.Empty, alerts, cancellationToken);
        }

        var delivery = await analyticsReports.DeliverRunReportAsync(
            request.TenantId,
            Guid.Empty,
            AnalyticsEngineType.AiRiskScoring,
            alerts,
            "ManualAnalyticsRunAll",
            cancellationToken);

        return ApiResponse<AnalyticsResultDto>.Ok(new AnalyticsResultDto(
            Guid.Empty,
            "AllEngines",
            totalFindings,
            JsonSerializer.Serialize(summaries),
            delivery?.ReportId,
            delivery?.RecipientCount ?? 0));
    }
}
