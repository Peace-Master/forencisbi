using ForensicPlatform.Application.Common;
using ForensicPlatform.Application.Common.Interfaces;using ForensicPlatform.Application.Features.Dashboard.Queries;
using ForensicPlatform.Domain.Enums;
using ForensicPlatform.Domain.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace ForensicPlatform.Application.Features.Analytics.Commands;

public record RunAnalyticsCommand(
    Guid TenantId,
    AnalyticsEngineType EngineType,
    bool SuppressEmail = false) : IRequest<ApiResponse<AnalyticsResultDto>>;

public class RunAnalyticsCommandHandler(
    IAnalyticsService analyticsService,
    IApplicationDbContext db,
    ITransactionFlagService transactionFlags,
    INotificationService notifications,
    IAnalyticsReportService analyticsReports)
    : IRequestHandler<RunAnalyticsCommand, ApiResponse<AnalyticsResultDto>>
{
    public async Task<ApiResponse<AnalyticsResultDto>> Handle(RunAnalyticsCommand request, CancellationToken cancellationToken)
    {
        if (!await DataSourceReadiness.HasActiveDataSourceAsync(db, request.TenantId, cancellationToken))
        {
            return ApiResponse<AnalyticsResultDto>.Fail(
                "Connect and activate a data source before running analytics.");
        }

        var run = new Domain.Entities.AnalyticsRun
        {
            TenantId = request.TenantId,
            EngineType = request.EngineType,
            Status = "Running"
        };
        db.AnalyticsRuns.Add(run);
        await db.SaveChangesAsync(cancellationToken);

        try
        {
            var result = await analyticsService.RunEngineAsync(request.TenantId, request.EngineType, cancellationToken);

            var createdAlerts = new List<Domain.Entities.ForensicAlert>();
            foreach (var finding in result.Alerts)
            {
                var alert = new Domain.Entities.ForensicAlert
                {
                    TenantId = request.TenantId,
                    EngineType = request.EngineType,
                    Severity = Enum.Parse<AlertSeverity>(finding.Severity, true),
                    Title = finding.Title,
                    Description = finding.Description,
                    EntityType = finding.EntityType,
                    EntityId = finding.EntityId,
                    RiskScore = finding.RiskScore,
                    MetadataJson = finding.MetadataJson
                };
                db.Alerts.Add(alert);
                createdAlerts.Add(alert);
            }

            run.Status = "Completed";
            run.FindingsCount = result.FindingsCount;
            run.CompletedAt = DateTime.UtcNow;
            run.ResultSummaryJson = result.SummaryJson;
            await db.SaveChangesAsync(cancellationToken);

            await transactionFlags.SyncFlagsFromAlertsAsync(request.TenantId, cancellationToken);

            Guid? reportId = null;
            int emailedTo = 0;
            if (!request.SuppressEmail)
            {
                await notifications.SendAnalyticsSummaryAsync(request.TenantId, run.Id, createdAlerts, cancellationToken);
                var delivery = await analyticsReports.DeliverRunReportAsync(
                    request.TenantId,
                    run.Id,
                    request.EngineType,
                    createdAlerts,
                    "ManualAnalyticsRun",
                    cancellationToken);
                if (delivery is not null)
                {
                    reportId = delivery.ReportId;
                    emailedTo = delivery.RecipientCount;
                }
            }

            return ApiResponse<AnalyticsResultDto>.Ok(new AnalyticsResultDto(
                run.Id,
                request.EngineType.ToString(),
                result.FindingsCount,
                result.SummaryJson,
                reportId,
                emailedTo));
        }
        catch (Exception ex)
        {
            run.Status = "Failed";
            run.CompletedAt = DateTime.UtcNow;
            run.ResultSummaryJson = $"{{\"error\":\"{ex.Message}\"}}";
            await db.SaveChangesAsync(cancellationToken);
            return ApiResponse<AnalyticsResultDto>.Fail($"Analytics run failed: {ex.Message}");
        }
    }
}

public record AnalyticsResultDto(
    Guid RunId,
    string EngineType,
    int FindingsCount,
    string SummaryJson,
    Guid? ReportId = null,
    int EmailedTo = 0);
