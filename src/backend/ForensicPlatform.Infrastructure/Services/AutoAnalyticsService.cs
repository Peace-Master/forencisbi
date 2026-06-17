using ForensicPlatform.Application.Common.Interfaces;
using ForensicPlatform.Application.Features.Analytics.Commands;
using ForensicPlatform.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using ForensicPlatform.Infrastructure.Persistence;

namespace ForensicPlatform.Infrastructure.Services;

public class AutoAnalyticsService(
    IMediator mediator,
    ApplicationDbContext db,
    IAnalyticsReportService analyticsReports,
    ILiveNotificationDispatcher liveNotifications,
    INotificationService notifications,
    IConfiguration configuration,
    ILogger<AutoAnalyticsService> logger) : IAutoAnalyticsService
{
    public async Task<AutoAnalyticsResult> RunAllEnginesAsync(Guid tenantId, CancellationToken cancellationToken = default)
    {
        if (!configuration.GetValue("AutoAnalytics:Enabled", true))
        {
            logger.LogInformation("Auto-analytics disabled; skipping post-import analysis for tenant {TenantId}", tenantId);
            return new AutoAnalyticsResult(0, 0, []);
        }

        logger.LogInformation("Starting automatic forensic analysis for tenant {TenantId}", tenantId);
        var batchStarted = DateTime.UtcNow;

        var results = new List<AutoAnalyticsEngineResult>();
        var totalFindings = 0;

        foreach (AnalyticsEngineType engine in Enum.GetValues<AnalyticsEngineType>())
        {
            try
            {
                var response = await mediator.Send(
                    new RunAnalyticsCommand(tenantId, engine, SuppressEmail: true),
                    cancellationToken);
                var count = response.Success && response.Data is not null ? response.Data.FindingsCount : 0;
                totalFindings += count;
                results.Add(new AutoAnalyticsEngineResult(
                    engine.ToString(),
                    count,
                    response.Success,
                    response.Success ? null : response.Message));
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Auto-analytics failed for engine {Engine}", engine);
                results.Add(new AutoAnalyticsEngineResult(engine.ToString(), 0, false, ex.Message));
            }
        }

        var alerts = await db.Alerts
            .Where(a => a.TenantId == tenantId && !a.IsDeleted && a.CreatedAt >= batchStarted)
            .OrderByDescending(a => a.Severity)
            .ToListAsync(cancellationToken);

        if (alerts.Count > 0)
        {
            await notifications.SendAnalyticsSummaryAsync(tenantId, Guid.Empty, alerts, cancellationToken);
        }

        var delivery = await analyticsReports.DeliverBatchReportAsync(
            tenantId,
            alerts,
            "AutomaticImportAnalysis",
            cancellationToken);

        var severity = totalFindings > 0 ? "Warning" : "Info";
        await liveNotifications.NotifyTenantAsync(
            tenantId,
            new LiveNotificationMessage(
                "AutoAnalytics",
                "Import data analysed automatically",
                totalFindings > 0
                    ? $"Analysis found {totalFindings} finding(s). Detailed report emailed to all users."
                    : "Analysis completed with no new findings.",
                severity),
            requireVerifiedLive: false,
            cancellationToken);

        logger.LogInformation(
            "Automatic forensic analysis completed for tenant {TenantId}: {TotalFindings} findings across {Engines} engines",
            tenantId,
            totalFindings,
            results.Count);

        return new AutoAnalyticsResult(totalFindings, results.Count, results);
    }
}
