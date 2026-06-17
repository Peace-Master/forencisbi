using System.Text;
using ForensicPlatform.Application.Common.Interfaces;
using ForensicPlatform.Domain.Entities;
using ForensicPlatform.Domain.Enums;
using ForensicPlatform.Infrastructure.Configuration;
using ForensicPlatform.Infrastructure.Persistence;
using ForensicPlatform.Infrastructure.Services.Email;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Net.Mail;

namespace ForensicPlatform.Infrastructure.Services.Analytics;

public class AnalyticsReportService(
    ApplicationDbContext db,
    IEmailSender emailSender,
    IMemoryCache cache,
    IOptions<EmailSettings> emailOptions,
    IOptions<AnalyticsReportSettings> reportOptions,
    IAuditLogService auditLog,
    ILogger<AnalyticsReportService> logger) : IAnalyticsReportService
{
    private static string CacheKey(Guid tenantId, Guid reportId) => $"analytics-report:{tenantId}:{reportId}";

    public Task<AnalyticsReportDeliveryResult?> DeliverRunReportAsync(
        Guid tenantId,
        Guid runId,
        AnalyticsEngineType engineType,
        IReadOnlyList<ForensicAlert> alerts,
        string trigger,
        CancellationToken cancellationToken = default)
    {
        if (!reportOptions.Value.EmailAllUsersOnManualRun)
            return Task.FromResult<AnalyticsReportDeliveryResult?>(null);

        return DeliverInternalAsync(
            tenantId,
            alerts,
            $"Forensic Analytics Report — {engineType}",
            $"Manual analytics run ({engineType})",
            trigger,
            runId,
            cancellationToken);
    }

    public Task<AnalyticsReportDeliveryResult?> DeliverBatchReportAsync(
        Guid tenantId,
        IReadOnlyList<ForensicAlert> alerts,
        string trigger,
        CancellationToken cancellationToken = default)
    {
        if (!reportOptions.Value.EmailAllUsersOnImport)
            return Task.FromResult<AnalyticsReportDeliveryResult?>(null);

        return DeliverInternalAsync(
            tenantId,
            alerts,
            "Forensic Analytics Report — Import Analysis",
            trigger,
            trigger,
            null,
            cancellationToken);
    }

    public Task<(byte[] Content, string ContentType, string FileName)?> GetStoredReportAsync(
        Guid tenantId,
        Guid reportId,
        CancellationToken cancellationToken = default)
    {
        if (cache.TryGetValue(CacheKey(tenantId, reportId), out StoredReport? stored) && stored is not null)
            return Task.FromResult<(byte[], string, string)?>((stored.Content, stored.ContentType, stored.FileName));

        return Task.FromResult<(byte[], string, string)?>(null);
    }

    private async Task<AnalyticsReportDeliveryResult?> DeliverInternalAsync(
        Guid tenantId,
        IReadOnlyList<ForensicAlert> alerts,
        string subject,
        string summaryLine,
        string trigger,
        Guid? runId,
        CancellationToken cancellationToken)
    {
        if (!emailOptions.Value.Enabled)
        {
            logger.LogWarning("Email disabled; skipping analytics report delivery for tenant {TenantId}", tenantId);
            return null;
        }

        var recipients = await GetTenantRecipientEmailsAsync(tenantId, cancellationToken);
        if (recipients.Count == 0)
        {
            logger.LogWarning("No deliverable recipients for analytics report, tenant {TenantId}", tenantId);
            return null;
        }

        var tenant = await db.Tenants.AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == tenantId, cancellationToken);
        var tenantName = tenant?.Name ?? "Tenant";

        var fileName = $"forensic_analytics_{DateTime.UtcNow:yyyyMMdd_HHmmss}.csv";
        var csv = BuildDetailedCsv(tenantName, summaryLine, alerts);
        var bytes = Encoding.UTF8.GetBytes(csv);
        var reportId = Guid.NewGuid();

        cache.Set(
            CacheKey(tenantId, reportId),
            new StoredReport(bytes, "text/csv", fileName),
            TimeSpan.FromHours(24));

        var body = BuildEmailBody(tenantName, summaryLine, alerts, trigger, runId);

        try
        {
            await emailSender.SendWithAttachmentsAsync(
                recipients,
                subject,
                body,
                [new EmailAttachment(fileName, bytes, "text/csv")],
                cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to email analytics report for tenant {TenantId}", tenantId);
            return null;
        }

        await auditLog.LogAsync(
            tenantId,
            null,
            "AnalyticsReportEmailed",
            "AnalyticsReport",
            runId,
            newValues: System.Text.Json.JsonSerializer.Serialize(new
            {
                reportId,
                trigger,
                findingCount = alerts.Count,
                recipients = recipients.Count,
                fileName
            }),
            cancellationToken: cancellationToken);

        logger.LogInformation(
            "Delivered analytics report {ReportId} to {Count} recipients for tenant {TenantId}",
            reportId,
            recipients.Count,
            tenantId);

        return new AnalyticsReportDeliveryResult(reportId, fileName, recipients.Count, alerts.Count);
    }

    private static string BuildDetailedCsv(string tenantName, string summaryLine, IReadOnlyList<ForensicAlert> alerts)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"Tenant,{Escape(tenantName)}");
        sb.AppendLine($"Generated (UTC),{DateTime.UtcNow:u}");
        sb.AppendLine($"Summary,{Escape(summaryLine)}");
        sb.AppendLine();
        sb.AppendLine("Severity,Engine,Title,Description,Risk Score,Entity Type,Entity Id,Created At");

        foreach (var alert in alerts.OrderByDescending(a => a.Severity).ThenByDescending(a => a.CreatedAt))
        {
            sb.AppendLine(string.Join(",",
                Escape(alert.Severity.ToString()),
                Escape(alert.EngineType.ToString()),
                Escape(alert.Title),
                Escape(alert.Description),
                alert.RiskScore?.ToString("F1") ?? "",
                Escape(alert.EntityType ?? ""),
                alert.EntityId?.ToString() ?? "",
                alert.CreatedAt.ToString("u")));
        }

        if (alerts.Count == 0)
            sb.AppendLine("None,No findings,,,,,");

        return sb.ToString();
    }

    private static string BuildEmailBody(
        string tenantName,
        string summaryLine,
        IReadOnlyList<ForensicAlert> alerts,
        string trigger,
        Guid? runId)
    {
        var sb = new StringBuilder();
        sb.Append("<p>Hello,</p>");
        sb.Append("<p>A forensic analytics report is attached for <strong>")
            .Append(System.Net.WebUtility.HtmlEncode(tenantName))
            .Append("</strong>.</p>");
        sb.Append("<p><strong>Summary:</strong> ")
            .Append(System.Net.WebUtility.HtmlEncode(summaryLine))
            .Append("</p>");
        sb.Append("<ul>");
        sb.Append("<li><strong>Trigger:</strong> ")
            .Append(System.Net.WebUtility.HtmlEncode(trigger))
            .Append("</li>");
        sb.Append("<li><strong>Findings:</strong> ")
            .Append(alerts.Count)
            .Append("</li>");
        if (runId.HasValue)
        {
            sb.Append("<li><strong>Run ID:</strong> ")
                .Append(runId.Value)
                .Append("</li>");
        }
        sb.Append("</ul>");

        if (alerts.Count > 0)
        {
            sb.Append("<p><strong>Top findings:</strong></p><ul>");
            foreach (var alert in alerts.OrderByDescending(a => a.Severity).Take(10))
            {
                sb.Append("<li><strong>")
                    .Append(alert.Severity)
                    .Append("</strong> [")
                    .Append(alert.EngineType)
                    .Append("]: ")
                    .Append(System.Net.WebUtility.HtmlEncode(alert.Title))
                    .Append("</li>");
            }
            sb.Append("</ul>");
        }

        sb.Append("<p>The full detailed report is attached as CSV.</p>");
        sb.Append("<p><em>Forensic BI Tool</em></p>");
        return sb.ToString();
    }

    private async Task<IReadOnlyList<string>> GetTenantRecipientEmailsAsync(
        Guid tenantId,
        CancellationToken cancellationToken)
    {
        var excludeDomains = emailOptions.Value.ExcludeRecipientDomains
            .Where(d => !string.IsNullOrWhiteSpace(d))
            .Select(d => d.Trim().TrimStart('@').ToLowerInvariant())
            .ToHashSet();

        var emails = await db.Users
            .AsNoTracking()
            .Where(u => u.TenantId == tenantId && u.IsActive && !u.IsDeleted)
            .Select(u => u.Email)
            .Distinct()
            .ToListAsync(cancellationToken);

        return emails.Where(e => IsDeliverableEmail(e, excludeDomains)).ToList();
    }

    private static bool IsDeliverableEmail(string email, HashSet<string> excludeDomains)
    {
        if (string.IsNullOrWhiteSpace(email)) return false;
        try
        {
            var address = new MailAddress(email.Trim());
            var domain = address.Address.Split('@').LastOrDefault()?.ToLowerInvariant();
            return domain is not null && !excludeDomains.Contains(domain);
        }
        catch
        {
            return false;
        }
    }

    private static string Escape(string value) =>
        $"\"{value.Replace("\"", "\"\"")}\"";

    private sealed record StoredReport(byte[] Content, string ContentType, string FileName);
}
