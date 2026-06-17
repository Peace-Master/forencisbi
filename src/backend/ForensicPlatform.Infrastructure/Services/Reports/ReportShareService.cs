using ForensicPlatform.Application.Common.Interfaces;
using ForensicPlatform.Application.DTOs.Reports;
using ForensicPlatform.Domain.Enums;
using ForensicPlatform.Infrastructure.Configuration;
using ForensicPlatform.Infrastructure.Persistence;
using ForensicPlatform.Infrastructure.Services.Email;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Net.Mail;
using System.Text;

namespace ForensicPlatform.Infrastructure.Services.Reports;

public class ReportShareService(
    ApplicationDbContext db,
    IReportService reportService,
    IEmailSender emailSender,
    IAuditLogService auditLog,
    IOptions<EmailSettings> emailOptions,
    ILogger<ReportShareService> logger) : IReportShareService
{
    public async Task<(ShareReportResultDto? Result, string? Error)> ShareAsync(
        Guid tenantId,
        Guid actorUserId,
        ReportType reportType,
        ReportFormat format,
        IReadOnlyList<Guid> userIds,
        string? message,
        CancellationToken cancellationToken = default)
    {
        if (userIds is null || userIds.Count == 0)
            return (null, "Select at least one user.");

        if (!emailOptions.Value.Enabled)
            return (null, "Email is disabled. Configure SMTP settings to share reports.");

        var excludeDomains = emailOptions.Value.ExcludeRecipientDomains
            .Where(d => !string.IsNullOrWhiteSpace(d))
            .Select(d => d.Trim().TrimStart('@').ToLowerInvariant())
            .ToHashSet();

        var users = await db.Users
            .AsNoTracking()
            .Where(u => u.TenantId == tenantId && userIds.Contains(u.Id) && u.IsActive && !u.IsDeleted)
            .ToListAsync(cancellationToken);

        if (users.Count == 0)
            return (null, "No active users found for the selected IDs.");

        var recipients = users
            .Select(u => u.Email)
            .Where(e => IsDeliverableEmail(e, excludeDomains))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (recipients.Count == 0)
            return (null, "Selected users do not have deliverable email addresses.");

        var report = await reportService.GenerateAsync(tenantId, reportType, format, cancellationToken);
        var definition = reportService.GetAvailableReports().First(r => r.ReportType == reportType);

        var body = new StringBuilder();
        body.Append("<p>Hello,</p>");
        body.Append("<p>An administrator has shared a forensic report with you:</p>");
        body.Append("<p><strong>")
            .Append(System.Net.WebUtility.HtmlEncode(definition.Name))
            .Append("</strong></p>");
        if (!string.IsNullOrWhiteSpace(message))
        {
            body.Append("<p>")
                .Append(System.Net.WebUtility.HtmlEncode(message.Trim()))
                .Append("</p>");
        }
        body.Append("<p>The report is attached to this email.</p>");
        body.Append("<p><em>Forensic BI Tool</em></p>");

        try
        {
            await emailSender.SendWithAttachmentsAsync(
                recipients,
                $"Shared report: {definition.Name}",
                body.ToString(),
                [new EmailAttachment(report.FileName, report.Content, report.ContentType)],
                cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to email report {ReportType} to selected users", reportType);
            return (null, $"Failed to send email: {ex.Message}");
        }

        await auditLog.LogAsync(
            tenantId,
            actorUserId,
            "ReportSharedByEmail",
            "Report",
            null,
            newValues: System.Text.Json.JsonSerializer.Serialize(new
            {
                reportType = reportType.ToString(),
                format = format.ToString(),
                recipients,
                report.FileName
            }),
            cancellationToken: cancellationToken);

        logger.LogInformation(
            "Shared report {ReportType} with {Count} recipient(s) in tenant {TenantId}",
            reportType,
            recipients.Count,
            tenantId);

        return (new ShareReportResultDto(recipients.Count, recipients, definition.Name), null);
    }

    private static bool IsDeliverableEmail(string email, HashSet<string> excludeDomains)
    {
        if (string.IsNullOrWhiteSpace(email))
            return false;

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
}
