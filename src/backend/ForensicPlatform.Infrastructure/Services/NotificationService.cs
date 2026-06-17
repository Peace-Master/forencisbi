using ForensicPlatform.Application.Common.Interfaces;
using ForensicPlatform.Domain.Entities;
using ForensicPlatform.Domain.Enums;
using ForensicPlatform.Infrastructure.Configuration;
using ForensicPlatform.Infrastructure.Persistence;
using ForensicPlatform.Infrastructure.Services.Email;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Net.Mail;
using System.Text;

namespace ForensicPlatform.Infrastructure.Services;

public class NotificationService(
    ApplicationDbContext db,
    IEmailSender emailSender,
    IOptions<EmailSettings> emailOptions,
    ILogger<NotificationService> logger) : INotificationService
{
    public Task SendAlertAsync(ForensicAlert alert, CancellationToken cancellationToken = default)
    {
        logger.LogInformation("Alert notification [{Severity}] {Title} for tenant {TenantId}",
            alert.Severity, alert.Title, alert.TenantId);

        if (alert.Severity is AlertSeverity.Low)
            return Task.CompletedTask;

        var body = BuildAlertBody(alert);
        return SendToTenantAsync(
            alert.TenantId,
            $"[{alert.Severity}] Forensic alert: {alert.Title}",
            body,
            cancellationToken);
    }

    public Task SendAnalyticsSummaryAsync(
        Guid tenantId,
        Guid runId,
        IReadOnlyList<ForensicAlert> alerts,
        CancellationToken cancellationToken = default)
    {
        if (alerts.Count == 0)
            return Task.CompletedTask;

        logger.LogInformation("Analytics summary for tenant {TenantId}: {Count} alerts from run {RunId}",
            tenantId, alerts.Count, runId);

        var body = new StringBuilder();
        body.Append("<p>Analytics completed with the following findings:</p><ul>");
        foreach (var alert in alerts.OrderByDescending(a => a.Severity))
        {
            body.Append("<li><strong>")
                .Append(alert.Severity)
                .Append("</strong>: ")
                .Append(System.Net.WebUtility.HtmlEncode(alert.Title))
                .Append(" — ")
                .Append(System.Net.WebUtility.HtmlEncode(alert.Description))
                .Append("</li>");
        }
        body.Append("</ul>");

        return SendToTenantAsync(
            tenantId,
            $"Forensic analytics: {alerts.Count} finding(s) detected",
            body.ToString(),
            cancellationToken);
    }

    public Task SendLiveNotificationAsync(
        Guid tenantId,
        string type,
        string title,
        string message,
        string severity,
        CancellationToken cancellationToken = default)
    {
        var settings = emailOptions.Value;
        if (!settings.LiveNotificationSeverities.Contains(severity, StringComparer.OrdinalIgnoreCase))
            return Task.CompletedTask;

        logger.LogInformation("Live notification email [{Severity}] {Type}: {Title}", severity, type, title);

        var body = $"""
            <p><strong>{System.Net.WebUtility.HtmlEncode(title)}</strong></p>
            <p>{System.Net.WebUtility.HtmlEncode(message)}</p>
            <p><em>Type: {System.Net.WebUtility.HtmlEncode(type)} | Severity: {System.Net.WebUtility.HtmlEncode(severity)}</em></p>
            """;

        return SendToTenantAsync(
            tenantId,
            $"[{severity}] {title}",
            body,
            cancellationToken);
    }

    public Task SendPosFraudAlertAsync(
        Guid tenantId,
        PosFraudAlert alert,
        string transactionNumber,
        CancellationToken cancellationToken = default)
    {
        if (alert.RiskLevel is PosRiskLevel.Normal or PosRiskLevel.LowRisk)
            return Task.CompletedTask;

        logger.LogInformation(
            "POS fraud alert email for transaction {TransactionNumber}: {RiskLevel} score {Score}",
            transactionNumber, alert.RiskLevel, alert.FraudScore);

        var body = $"""
            <p>A POS transaction has been flagged for review.</p>
            <ul>
              <li><strong>Transaction:</strong> {System.Net.WebUtility.HtmlEncode(transactionNumber)}</li>
              <li><strong>Risk level:</strong> {alert.RiskLevel}</li>
              <li><strong>Fraud score:</strong> {alert.FraudScore:F0}/100</li>
              <li><strong>Recommendation:</strong> {System.Net.WebUtility.HtmlEncode(alert.Recommendation ?? "Review required")}</li>
            </ul>
            """;

        return SendToTenantAsync(
            tenantId,
            $"POS fraud alert: {transactionNumber} ({alert.RiskLevel})",
            body,
            cancellationToken);
    }

    private async Task SendToTenantAsync(
        Guid tenantId,
        string subject,
        string htmlBody,
        CancellationToken cancellationToken)
    {
        var recipients = await GetTenantRecipientEmailsAsync(tenantId, cancellationToken);
        if (recipients.Count == 0)
        {
            logger.LogWarning("No deliverable email recipients for tenant {TenantId}", tenantId);
            return;
        }

        try
        {
            await emailSender.SendAsync(recipients, subject, htmlBody, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to send email to tenant {TenantId}: {Subject}", tenantId, subject);
        }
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

        return emails
            .Where(e => IsDeliverableEmail(e, excludeDomains))
            .ToList();
    }

    private static bool IsDeliverableEmail(string email, HashSet<string> excludeDomains)
    {
        if (string.IsNullOrWhiteSpace(email))
            return false;

        try
        {
            var address = new MailAddress(email.Trim());
            if (string.IsNullOrWhiteSpace(address.Address))
                return false;

            var domain = address.Address.Split('@').LastOrDefault()?.ToLowerInvariant();
            return domain is not null && !excludeDomains.Contains(domain);
        }
        catch
        {
            return false;
        }
    }

    private static string BuildAlertBody(ForensicAlert alert)
    {
        return $"""
            <p><strong>{System.Net.WebUtility.HtmlEncode(alert.Title)}</strong></p>
            <p>{System.Net.WebUtility.HtmlEncode(alert.Description)}</p>
            <ul>
              <li><strong>Severity:</strong> {alert.Severity}</li>
              <li><strong>Engine:</strong> {alert.EngineType}</li>
              <li><strong>Risk score:</strong> {alert.RiskScore?.ToString() ?? "N/A"}</li>
            </ul>
            """;
    }
}
