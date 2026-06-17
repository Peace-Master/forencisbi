using System.Text.Json;
using ForensicPlatform.Application.Common.Interfaces;
using ForensicPlatform.Domain.Entities;
using ForensicPlatform.Domain.Enums;
using ForensicPlatform.Infrastructure.DataSources;
using ForensicPlatform.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace ForensicPlatform.Infrastructure.Services;

public class TransactionFlagService(
    ApplicationDbContext db,
    IAuditLogService auditLog,
    ILiveNotificationDispatcher liveNotifications,
    ILogger<TransactionFlagService> logger) : ITransactionFlagService
{
    public async Task<TransactionFlagResult> FlagPaymentAsync(
        Guid tenantId,
        Guid paymentId,
        string reason,
        TransactionFlagSource source,
        Guid? userId = null,
        AnalyticsEngineType? engineType = null,
        Guid? alertId = null,
        bool notifyLive = false,
        CancellationToken cancellationToken = default)
    {
        var payment = await db.Payments
            .FirstOrDefaultAsync(p => p.Id == paymentId && p.TenantId == tenantId && !p.IsDeleted, cancellationToken);
        if (payment is null)
            return new TransactionFlagResult(false, "Payment not found.");

        var existing = await db.Set<TransactionFlag>()
            .Where(f => f.TenantId == tenantId && f.PaymentId == paymentId && f.IsActive && !f.IsDeleted)
            .ToListAsync(cancellationToken);
        foreach (var flag in existing)
        {
            flag.IsActive = false;
            flag.ClearedAt = DateTime.UtcNow;
            flag.ClearedByUserId = userId;
        }

        var record = new TransactionFlag
        {
            TenantId = tenantId,
            PaymentId = paymentId,
            Reason = reason,
            Source = source,
            EngineType = engineType,
            FlaggedByUserId = userId,
            AlertId = alertId?.ToString(),
            FlaggedAt = DateTime.UtcNow,
            IsActive = true
        };
        db.Set<TransactionFlag>().Add(record);

        payment.IsFlagged = true;
        payment.IsAnomaly = true;
        payment.FlagReason = reason;
        payment.FlaggedAt = record.FlaggedAt;
        payment.FlagSource = source;
        if (engineType.HasValue && payment.RiskScore is null)
            payment.RiskScore = 75;

        await auditLog.LogAsync(
            tenantId,
            userId,
            "TransactionFlagged",
            "Payment",
            paymentId,
            oldValues: null,
            newValues: JsonSerializer.Serialize(new { reason, source = source.ToString(), engine = engineType?.ToString(), payment.PaymentNumber }),
            cancellationToken: cancellationToken);

        await db.SaveChangesAsync(cancellationToken);

        if (notifyLive)
        {
            await liveNotifications.NotifyTenantAsync(
                tenantId,
                new LiveNotificationMessage(
                    "TransactionFlagged",
                    $"Transaction flagged: {payment.PaymentNumber}",
                    reason,
                    "Warning"),
                requireVerifiedLive: false,
                cancellationToken: cancellationToken);
        }

        logger.LogInformation("Flagged payment {PaymentNumber} for tenant {TenantId}: {Reason}", payment.PaymentNumber, tenantId, reason);
        return new TransactionFlagResult(true, "Transaction flagged.", record.Id);
    }

    public async Task<bool> UnflagPaymentAsync(
        Guid tenantId,
        Guid paymentId,
        Guid? userId = null,
        string? reason = null,
        CancellationToken cancellationToken = default)
    {
        var payment = await db.Payments
            .FirstOrDefaultAsync(p => p.Id == paymentId && p.TenantId == tenantId && !p.IsDeleted, cancellationToken);
        if (payment is null) return false;

        var flags = await db.Set<TransactionFlag>()
            .Where(f => f.TenantId == tenantId && f.PaymentId == paymentId && f.IsActive && !f.IsDeleted)
            .ToListAsync(cancellationToken);

        foreach (var flag in flags)
        {
            flag.IsActive = false;
            flag.ClearedAt = DateTime.UtcNow;
            flag.ClearedByUserId = userId;
        }

        payment.IsFlagged = false;
        var previousReason = payment.FlagReason;
        payment.FlagReason = null;
        payment.FlaggedAt = null;
        payment.FlagSource = null;

        await auditLog.LogAsync(
            tenantId,
            userId,
            "TransactionUnflagged",
            "Payment",
            paymentId,
            oldValues: JsonSerializer.Serialize(new { payment.PaymentNumber, reason = previousReason }),
            newValues: JsonSerializer.Serialize(new { reason = reason ?? "Manual review cleared flag." }),
            cancellationToken: cancellationToken);

        await db.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<int> SyncFlagsFromAlertsAsync(Guid tenantId, CancellationToken cancellationToken = default)
    {
        var alerts = await db.Alerts
            .Where(a => a.TenantId == tenantId && !a.IsDeleted && !a.IsResolved)
            .OrderByDescending(a => a.CreatedAt)
            .ToListAsync(cancellationToken);

        var flagged = 0;
        foreach (var alert in alerts)
        {
            Guid? paymentId = alert.EntityType?.Equals("Payment", StringComparison.OrdinalIgnoreCase) == true
                ? alert.EntityId
                : null;

            if (paymentId is null && !string.IsNullOrWhiteSpace(alert.MetadataJson))
            {
                try
                {
                    using var doc = JsonDocument.Parse(alert.MetadataJson);
                    if (doc.RootElement.TryGetProperty("payment_number", out var pn))
                    {
                        var number = pn.GetString();
                        if (!string.IsNullOrWhiteSpace(number))
                        {
                            paymentId = await db.Payments
                                .Where(p => p.TenantId == tenantId && p.PaymentNumber == number && !p.IsDeleted)
                                .Select(p => p.Id)
                                .FirstOrDefaultAsync(cancellationToken);
                        }
                    }
                }
                catch { /* ignore malformed metadata */ }
            }

            if (paymentId is null || paymentId == Guid.Empty) continue;

            var result = await FlagPaymentAsync(
                tenantId,
                paymentId.Value,
                alert.Description,
                TransactionFlagSource.Analytics,
                engineType: alert.EngineType,
                alertId: alert.Id,
                cancellationToken: cancellationToken);

            if (result.Success) flagged++;
        }

        return flagged;
    }

    public async Task<int> ScanImportedPaymentsAsync(
        Guid tenantId,
        TransactionFlagSource source,
        IEnumerable<Guid>? paymentIds = null,
        bool notifyLive = false,
        CancellationToken cancellationToken = default)
    {
        var query = db.Payments.Where(p => p.TenantId == tenantId && !p.IsDeleted);
        if (paymentIds != null)
        {
            var ids = paymentIds.ToList();
            query = query.Where(p => ids.Contains(p.Id));
        }
        else
        {
            var cutoff = DateTime.UtcNow.AddHours(-1);
            query = query.Where(p => p.CreatedAt >= cutoff);
        }

        var payments = await query.ToListAsync(cancellationToken);
        if (payments.Count == 0) return 0;

        var vendors = await db.Vendors
            .Where(v => v.TenantId == tenantId && !v.IsDeleted)
            .ToListAsync(cancellationToken);
        var vendorByName = vendors.ToDictionary(v => v.Name, v => v, StringComparer.OrdinalIgnoreCase);

        var duplicateInvoices = payments
            .Where(p => !string.IsNullOrWhiteSpace(p.InvoiceNumber))
            .GroupBy(p => p.InvoiceNumber!, StringComparer.OrdinalIgnoreCase)
            .Where(g => g.Count() > 1)
            .SelectMany(g => g)
            .Select(p => p.Id)
            .ToHashSet();

        var flagged = 0;
        foreach (var payment in payments)
        {
            if (payment.IsFlagged) continue;

            string? reason = null;
            AnalyticsEngineType? engine = null;

            if (!string.IsNullOrWhiteSpace(payment.InitiatedBy)
                && payment.InitiatedBy.Equals(payment.ApprovedBy, StringComparison.OrdinalIgnoreCase))
            {
                reason = "Initiator and approver are the same user (segregation of duties breach).";
                engine = AnalyticsEngineType.SegregationOfDuties;
            }
            else if (!string.IsNullOrWhiteSpace(payment.VendorName)
                     && vendorByName.TryGetValue(payment.VendorName, out var vendor)
                     && (vendor.IsSuspended || vendor.IsBlacklisted))
            {
                reason = vendor.IsSuspended
                    ? "Payment to suspended vendor."
                    : "Payment to blacklisted vendor.";
                engine = AnalyticsEngineType.VendorRisk;
            }
            else if (duplicateInvoices.Contains(payment.Id))
            {
                reason = $"Duplicate invoice number detected: {payment.InvoiceNumber}.";
                engine = AnalyticsEngineType.DuplicatePayment;
            }
            else if (payment.Amount >= 50000)
            {
                reason = "High-value payment exceeds automatic review threshold.";
                engine = AnalyticsEngineType.AiRiskScoring;
            }

            if (reason is null) continue;

            var result = await FlagPaymentAsync(
                tenantId,
                payment.Id,
                reason,
                source,
                engineType: engine,
                notifyLive: false,
                cancellationToken: cancellationToken);

            if (result.Success) flagged++;
        }

        if (flagged > 0 && notifyLive)
        {
            await liveNotifications.NotifyTenantAsync(
                tenantId,
                new LiveNotificationMessage(
                    "ImportRedFlags",
                    $"{flagged} transaction red flag(s) detected",
                    $"Import scan flagged {flagged} payment(s) requiring review.",
                    "Warning"),
                requireVerifiedLive: false,
                cancellationToken: cancellationToken);
        }

        if (flagged > 0)
        {
            await auditLog.LogAsync(
                tenantId,
                null,
                "ImportScanCompleted",
                "PaymentBatch",
                null,
                newValues: JsonSerializer.Serialize(new { flagged, source = source.ToString(), scanned = payments.Count }),
                cancellationToken: cancellationToken);
        }

        return flagged;
    }
}
