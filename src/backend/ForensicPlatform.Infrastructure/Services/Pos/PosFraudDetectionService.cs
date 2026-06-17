using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using ForensicPlatform.Application.Common.Interfaces;
using ForensicPlatform.Application.Features.Dashboard.Queries;
using ForensicPlatform.Domain.Entities;
using ForensicPlatform.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace ForensicPlatform.Infrastructure.Services.Pos;

public class PosFraudDetectionService(
    IApplicationDbContext db,
    INotificationService notifications,
    ILogger<PosFraudDetectionService> logger) : IPosFraudDetectionService
{
    public async Task<PosStoreSettings> GetOrCreateSettingsAsync(Guid tenantId, CancellationToken cancellationToken = default)
    {
        var settings = await db.PosStoreSettings.FirstOrDefaultAsync(s => s.TenantId == tenantId, cancellationToken);
        if (settings is not null) return settings;

        settings = new PosStoreSettings { TenantId = tenantId };
        db.PosStoreSettings.Add(settings);
        await db.SaveChangesAsync(cancellationToken);
        return settings;
    }

    public async Task RecordCashierLoginAsync(
        Guid tenantId, Guid cashierId, string cashierName, string deviceId, string? location,
        CancellationToken cancellationToken = default)
    {
        db.PosCashierLogins.Add(new PosCashierLogin
        {
            TenantId = tenantId,
            CashierId = cashierId,
            CashierName = cashierName,
            DeviceId = deviceId,
            Location = location,
            LoggedInAt = DateTime.UtcNow,
            IsActive = true
        });
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task LogoutCashierAsync(Guid tenantId, Guid cashierId, string deviceId, CancellationToken cancellationToken = default)
    {
        var sessions = await db.PosCashierLogins
            .Where(l => l.TenantId == tenantId && l.CashierId == cashierId && l.DeviceId == deviceId && l.IsActive)
            .ToListAsync(cancellationToken);

        foreach (var session in sessions)
        {
            session.IsActive = false;
            session.LoggedOutAt = DateTime.UtcNow;
        }

        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<PosFraudAnalysisResult> CompleteAndAnalyzeAsync(
        Guid tenantId, CompletePosTransactionRequest request, CancellationToken cancellationToken = default)
    {
        var settings = await GetOrCreateSettingsAsync(tenantId, cancellationToken);
        var processedAt = request.ProcessedAt ?? DateTime.UtcNow;
        var fingerprint = ComputeItemFingerprint(request.CashierId, request.Amount, request.ItemsJson);

        var transaction = new PosTransaction
        {
            TenantId = tenantId,
            TransactionNumber = request.TransactionNumber.Trim(),
            CashierId = request.CashierId,
            CashierName = request.CashierName.Trim(),
            CustomerId = request.CustomerId,
            CustomerName = request.CustomerName,
            Kind = request.Kind,
            Amount = request.Amount,
            SubTotal = request.SubTotal,
            DiscountAmount = request.DiscountAmount,
            DiscountPercent = request.DiscountPercent,
            IsManualDiscount = request.IsManualDiscount,
            ManualPriceOverrideCount = request.ManualPriceOverrideCount,
            PaymentMethod = request.PaymentMethod,
            CashAmount = request.CashAmount,
            PaymentFailureCount = request.PaymentFailureCount,
            ProcessingDurationSeconds = request.ProcessingDurationSeconds,
            DeviceId = request.DeviceId,
            LoginLocation = request.LoginLocation,
            ItemsJson = request.ItemsJson,
            ItemFingerprint = fingerprint,
            ProcessedAt = processedAt
        };

        db.PosTransactions.Add(transaction);
        await db.SaveChangesAsync(cancellationToken);

        var hits = await EvaluateRulesAsync(transaction, settings, cancellationToken);
        var score = Math.Min(100, hits.Sum(h => h.Points));
        var riskLevel = MapRiskLevel(score);
        var reasons = hits.Select(h => h.Reason).Distinct().ToList();
        var recommendation = BuildRecommendation(score, hits);

        transaction.FraudScore = score;
        transaction.RiskLevel = riskLevel;
        transaction.UpdatedAt = DateTime.UtcNow;

        Guid? alertId = null;
        if (riskLevel != PosRiskLevel.Normal)
        {
            var alert = new PosFraudAlert
            {
                TenantId = tenantId,
                PosTransactionId = transaction.Id,
                FraudScore = score,
                RiskLevel = riskLevel,
                ReasonsJson = JsonSerializer.Serialize(reasons),
                Recommendation = recommendation,
                CreatedAt = DateTime.UtcNow
            };
            db.PosFraudAlerts.Add(alert);
            await db.SaveChangesAsync(cancellationToken);
            alertId = alert.Id;

            await notifications.SendPosFraudAlertAsync(
                tenantId, alert, transaction.TransactionNumber, cancellationToken);

            logger.LogInformation(
                "POS fraud alert {AlertId} for transaction {TransactionNumber}: {RiskLevel} score {Score}",
                alert.Id, transaction.TransactionNumber, riskLevel, score);
        }
        else
        {
            await db.SaveChangesAsync(cancellationToken);
        }

        return new PosFraudAnalysisResult(
            transaction.Id,
            transaction.TransactionNumber,
            riskLevel,
            score,
            reasons,
            recommendation,
            processedAt,
            alertId);
    }

    private async Task<List<PosFraudRuleHit>> EvaluateRulesAsync(
        PosTransaction tx, PosStoreSettings settings, CancellationToken cancellationToken)
    {
        var hits = new List<PosFraudRuleHit>();
        var now = tx.ProcessedAt;

        if (tx.Kind is PosTransactionKind.Sale or PosTransactionKind.Refund)
        {
            await EvaluateDiscountRuleAsync(tx, settings, hits, cancellationToken);
            await EvaluateRefundRuleAsync(tx, settings, hits, now, cancellationToken);
            await EvaluatePriceOverrideRuleAsync(tx, settings, hits, now, cancellationToken);
            await EvaluateUnusualAmountRuleAsync(tx, settings, hits, cancellationToken);
            await EvaluateDuplicateRuleAsync(tx, settings, hits, now, cancellationToken);
            EvaluateOutsideHoursRule(tx, settings, hits);
            EvaluateLargeCashRule(tx, settings, hits);
            EvaluateFailedPaymentsRule(tx, settings, hits);
            await EvaluateInventoryRuleAsync(tx, hits);
            await EvaluateRapidTransactionsRuleAsync(tx, settings, hits, now, cancellationToken);
            await EvaluateRepeatedCustomerRuleAsync(tx, settings, hits, now, cancellationToken);
            EvaluateHighValueManualDiscountRule(tx, settings, hits);
        }

        await EvaluateCancelledRuleAsync(tx, settings, hits, now, cancellationToken);
        await EvaluateNoSaleDrawerRuleAsync(tx, settings, hits, now, cancellationToken);
        await EvaluateSuspiciousLoginRuleAsync(tx, settings, hits, cancellationToken);

        return hits;
    }

    private async Task EvaluateDiscountRuleAsync(
        PosTransaction tx, PosStoreSettings settings, List<PosFraudRuleHit> hits, CancellationToken ct)
    {
        if (tx.Kind != PosTransactionKind.Sale) return;

        var avgDiscount = await db.PosTransactions
            .Where(t => t.TenantId == tx.TenantId && t.Kind == PosTransactionKind.Sale && t.Id != tx.Id && !t.IsDeleted)
            .Select(t => (decimal?)t.DiscountPercent)
            .AverageAsync(ct) ?? 0m;

        var exceedsMax = tx.DiscountPercent > settings.MaxDiscountPercent;
        var unusuallyHigh = avgDiscount > 0 && tx.DiscountPercent > avgDiscount * 2m && tx.DiscountPercent > 5m;

        if (exceedsMax || unusuallyHigh)
        {
            hits.Add(new PosFraudRuleHit(
                $"Large discount applied ({tx.DiscountPercent:0.#}% — store limit {settings.MaxDiscountPercent:0.#}%).",
                "Verify manager approval.",
                20));
        }
    }

    private async Task EvaluateRefundRuleAsync(
        PosTransaction tx, PosStoreSettings settings, List<PosFraudRuleHit> hits, DateTime now, CancellationToken ct)
    {
        var windowStart = now.AddMinutes(-settings.RefundWindowMinutes);
        var refundCount = await db.PosTransactions.CountAsync(t =>
            t.TenantId == tx.TenantId &&
            t.CashierId == tx.CashierId &&
            t.Kind == PosTransactionKind.Refund &&
            t.ProcessedAt >= windowStart &&
            t.Id != tx.Id &&
            !t.IsDeleted, ct);

        var includeCurrent = tx.Kind == PosTransactionKind.Refund ? refundCount + 1 : refundCount;
        if (includeCurrent >= settings.MaxRefundsInWindow)
        {
            hits.Add(new PosFraudRuleHit(
                $"Unusual number of refunds detected ({includeCurrent} in {settings.RefundWindowMinutes} minutes).",
                "Review refund history.",
                20));
        }
    }

    private async Task EvaluateCancelledRuleAsync(
        PosTransaction tx, PosStoreSettings settings, List<PosFraudRuleHit> hits, DateTime now, CancellationToken ct)
    {
        var windowStart = now.AddHours(-settings.VoidWindowHours);
        var voidCount = await db.PosTransactions.CountAsync(t =>
            t.TenantId == tx.TenantId &&
            t.CashierId == tx.CashierId &&
            (t.Kind == PosTransactionKind.Void || t.Kind == PosTransactionKind.Cancel) &&
            t.ProcessedAt >= windowStart &&
            t.Id != tx.Id &&
            !t.IsDeleted, ct);

        var includeCurrent = tx.Kind is PosTransactionKind.Void or PosTransactionKind.Cancel ? voidCount + 1 : voidCount;
        if (includeCurrent >= settings.MaxVoidsInWindow)
        {
            hits.Add(new PosFraudRuleHit(
                $"High number of cancelled sales ({includeCurrent} voids/cancellations in {settings.VoidWindowHours} hours).",
                "Investigate cashier activity.",
                15));
        }
    }

    private async Task EvaluatePriceOverrideRuleAsync(
        PosTransaction tx, PosStoreSettings settings, List<PosFraudRuleHit> hits, DateTime now, CancellationToken ct)
    {
        if (tx.Kind != PosTransactionKind.Sale || tx.ManualPriceOverrideCount <= 0) return;

        var windowStart = now.AddHours(-settings.PriceOverrideWindowHours);
        var overrideTotal = await db.PosTransactions
            .Where(t => t.TenantId == tx.TenantId && t.CashierId == tx.CashierId &&
                        t.Kind == PosTransactionKind.Sale && t.ProcessedAt >= windowStart && !t.IsDeleted)
            .SumAsync(t => t.ManualPriceOverrideCount, ct);

        if (overrideTotal >= settings.MaxPriceOverridesInWindow)
        {
            hits.Add(new PosFraudRuleHit(
                $"Frequent manual price overrides ({overrideTotal} overrides in {settings.PriceOverrideWindowHours} hours).",
                "Verify authorization.",
                15));
        }
    }

    private async Task EvaluateUnusualAmountRuleAsync(
        PosTransaction tx, PosStoreSettings settings, List<PosFraudRuleHit> hits, CancellationToken ct)
    {
        if (tx.Kind != PosTransactionKind.Sale) return;

        var avgAmount = await db.PosTransactions
            .Where(t => t.TenantId == tx.TenantId && t.Kind == PosTransactionKind.Sale && t.Id != tx.Id && !t.IsDeleted)
            .Select(t => (decimal?)t.Amount)
            .AverageAsync(ct);

        if (avgAmount is null or <= 0) return;

        if (tx.Amount >= avgAmount * settings.UnusualAmountMultiplier)
        {
            hits.Add(new PosFraudRuleHit(
                $"Transaction amount ({tx.Amount:0.00}) exceeds normal business pattern (average {avgAmount:0.00}).",
                "Verify customer purchase.",
                15));
        }
    }

    private async Task EvaluateDuplicateRuleAsync(
        PosTransaction tx, PosStoreSettings settings, List<PosFraudRuleHit> hits, DateTime now, CancellationToken ct)
    {
        if (tx.Kind != PosTransactionKind.Sale || string.IsNullOrEmpty(tx.ItemFingerprint)) return;

        var windowStart = now.AddMinutes(-settings.DuplicateWindowMinutes);
        var duplicateExists = await db.PosTransactions.AnyAsync(t =>
            t.TenantId == tx.TenantId &&
            t.CashierId == tx.CashierId &&
            t.Kind == PosTransactionKind.Sale &&
            t.Amount == tx.Amount &&
            t.ItemFingerprint == tx.ItemFingerprint &&
            t.ProcessedAt >= windowStart &&
            t.Id != tx.Id &&
            !t.IsDeleted, ct);

        if (duplicateExists)
        {
            hits.Add(new PosFraudRuleHit(
                "Possible duplicate transaction (same cashier, amount, and items within a short period).",
                "Check for accidental duplicate sale.",
                20));
        }
    }

    private static void EvaluateOutsideHoursRule(PosTransaction tx, PosStoreSettings settings, List<PosFraudRuleHit> hits)
    {
        if (tx.Kind != PosTransactionKind.Sale) return;

        var localTime = TimeOnly.FromDateTime(tx.ProcessedAt.ToLocalTime());
        if (localTime < settings.BusinessOpenTime || localTime > settings.BusinessCloseTime)
        {
            hits.Add(new PosFraudRuleHit(
                $"Transaction processed outside business hours ({localTime:HH:mm}; store hours {settings.BusinessOpenTime:HH:mm}–{settings.BusinessCloseTime:HH:mm}).",
                "Verify store opening schedule.",
                15));
        }
    }

    private static void EvaluateLargeCashRule(PosTransaction tx, PosStoreSettings settings, List<PosFraudRuleHit> hits)
    {
        if (tx.Kind != PosTransactionKind.Sale) return;
        if (tx.PaymentMethod is not (PosPaymentMethod.Cash or PosPaymentMethod.Mixed)) return;

        var cashPaid = tx.PaymentMethod == PosPaymentMethod.Cash ? tx.Amount : tx.CashAmount;
        if (cashPaid >= settings.LargeCashThreshold)
        {
            hits.Add(new PosFraudRuleHit(
                $"Large cash transaction ({cashPaid:0.00} cash paid).",
                "Confirm payment source.",
                10));
        }
    }

    private static void EvaluateFailedPaymentsRule(PosTransaction tx, PosStoreSettings settings, List<PosFraudRuleHit> hits)
    {
        if (tx.Kind != PosTransactionKind.Sale) return;
        if (tx.PaymentFailureCount >= settings.FailedPaymentThreshold)
        {
            hits.Add(new PosFraudRuleHit(
                $"Multiple failed payment attempts ({tx.PaymentFailureCount} failures before success).",
                "Check for card abuse.",
                15));
        }
    }

    private static Task EvaluateInventoryRuleAsync(PosTransaction tx, List<PosFraudRuleHit> hits)
    {
        if (tx.Kind != PosTransactionKind.Sale || string.IsNullOrWhiteSpace(tx.ItemsJson)) return Task.CompletedTask;

        try
        {
            using var doc = JsonDocument.Parse(tx.ItemsJson);
            foreach (var item in doc.RootElement.EnumerateArray())
            {
                var quantity = item.TryGetProperty("quantity", out var q) ? q.GetDecimal() : 0;
                var stockOnHand = item.TryGetProperty("stockOnHand", out var s) ? s.GetDecimal() : (decimal?)null;
                var name = item.TryGetProperty("name", out var n) ? n.GetString() : "item";

                if (stockOnHand is not null && quantity > stockOnHand)
                {
                    hits.Add(new PosFraudRuleHit(
                        $"Inventory inconsistency detected for {name} (sold {quantity}, stock on hand {stockOnHand}).",
                        "Audit stock levels.",
                        25));
                    break;
                }
            }
        }
        catch (JsonException)
        {
            // Ignore malformed item payloads.
        }

        return Task.CompletedTask;
    }

    private async Task EvaluateRapidTransactionsRuleAsync(
        PosTransaction tx, PosStoreSettings settings, List<PosFraudRuleHit> hits, DateTime now, CancellationToken ct)
    {
        if (tx.Kind != PosTransactionKind.Sale) return;

        var windowStart = now.AddMinutes(-settings.RapidWindowMinutes);
        var recent = await db.PosTransactions
            .Where(t => t.TenantId == tx.TenantId && t.CashierId == tx.CashierId &&
                        t.Kind == PosTransactionKind.Sale && t.ProcessedAt >= windowStart && !t.IsDeleted)
            .Select(t => t.ProcessingDurationSeconds)
            .ToListAsync(ct);

        if (recent.Count + 1 < settings.RapidTransactionCount) return;

        var avgSeconds = recent.Count > 0 ? recent.Average() : tx.ProcessingDurationSeconds;
        if (avgSeconds <= settings.RapidMaxAvgSeconds)
        {
            hits.Add(new PosFraudRuleHit(
                $"Transactions processed unusually fast ({recent.Count + 1} sales in {settings.RapidWindowMinutes} minutes, avg {avgSeconds:0.#}s each).",
                "Review cashier activity.",
                10));
        }
    }

    private async Task EvaluateRepeatedCustomerRuleAsync(
        PosTransaction tx, PosStoreSettings settings, List<PosFraudRuleHit> hits, DateTime now, CancellationToken ct)
    {
        if (tx.Kind != PosTransactionKind.Sale || tx.CustomerId is null || string.IsNullOrEmpty(tx.ItemFingerprint)) return;

        var windowStart = now.AddHours(-settings.RepeatedCustomerWindowHours);
        var repeatCount = await db.PosTransactions.CountAsync(t =>
            t.TenantId == tx.TenantId &&
            t.CustomerId == tx.CustomerId &&
            t.Kind == PosTransactionKind.Sale &&
            t.ItemFingerprint == tx.ItemFingerprint &&
            t.ProcessedAt >= windowStart &&
            t.Id != tx.Id &&
            !t.IsDeleted, ct);

        if (repeatCount + 1 >= settings.RepeatedCustomerCount)
        {
            hits.Add(new PosFraudRuleHit(
                $"Repeated purchase pattern detected ({repeatCount + 1} identical purchases by the same customer in {settings.RepeatedCustomerWindowHours} hours).",
                "Check for duplicate billing.",
                15));
        }
    }

    private static void EvaluateHighValueManualDiscountRule(
        PosTransaction tx, PosStoreSettings settings, List<PosFraudRuleHit> hits)
    {
        if (tx.Kind != PosTransactionKind.Sale) return;
        if (!tx.IsManualDiscount || tx.Amount < settings.HighValueThreshold) return;

        hits.Add(new PosFraudRuleHit(
            $"High-value sale with manual discount (amount {tx.Amount:0.00}, discount {tx.DiscountPercent:0.#}%).",
            "Manager approval required.",
            25));
    }

    private async Task EvaluateNoSaleDrawerRuleAsync(
        PosTransaction tx, PosStoreSettings settings, List<PosFraudRuleHit> hits, DateTime now, CancellationToken ct)
    {
        var windowStart = now.AddHours(-settings.NoSaleDrawerWindowHours);
        var drawerOpens = await db.PosTransactions.CountAsync(t =>
            t.TenantId == tx.TenantId &&
            t.CashierId == tx.CashierId &&
            t.Kind == PosTransactionKind.NoSaleDrawerOpen &&
            t.ProcessedAt >= windowStart &&
            !t.IsDeleted, ct);

        var includeCurrent = tx.Kind == PosTransactionKind.NoSaleDrawerOpen ? drawerOpens + 1 : drawerOpens;
        if (includeCurrent >= settings.MaxNoSaleDrawerOpens)
        {
            hits.Add(new PosFraudRuleHit(
                $"Frequent no-sale drawer openings ({includeCurrent} in {settings.NoSaleDrawerWindowHours} hours).",
                "Review cashier cash handling.",
                20));
        }
    }

    private async Task EvaluateSuspiciousLoginRuleAsync(
        PosTransaction tx, PosStoreSettings settings, List<PosFraudRuleHit> hits, CancellationToken ct)
    {
        var activeSessions = await db.PosCashierLogins
            .Where(l => l.TenantId == tx.TenantId && l.CashierId == tx.CashierId && l.IsActive && !l.IsDeleted)
            .ToListAsync(ct);

        var distinctDevices = activeSessions.Select(l => l.DeviceId).Distinct().Count();
        var distinctLocations = activeSessions.Select(l => l.Location ?? "unknown").Distinct().Count();

        if (distinctDevices > settings.MaxSimultaneousLoginDevices + 1)
        {
            hits.Add(new PosFraudRuleHit(
                $"Suspicious login activity (cashier active on {distinctDevices} devices simultaneously).",
                "Verify user credentials.",
                20));
        }
        else if (distinctLocations > 2 && activeSessions.Count > 1)
        {
            hits.Add(new PosFraudRuleHit(
                "Suspicious login activity (cashier logged in from unusual locations).",
                "Verify user credentials.",
                20));
        }
    }

    private static PosRiskLevel MapRiskLevel(int score) => score switch
    {
        >= 70 => PosRiskLevel.HighRisk,
        >= 50 => PosRiskLevel.MediumRisk,
        >= 30 => PosRiskLevel.LowRisk,
        _ => PosRiskLevel.Normal
    };

    private static string BuildRecommendation(int score, IReadOnlyList<PosFraudRuleHit> hits)
    {
        if (score >= 70) return "Immediate manager review required.";
        if (score >= 50) return "Supervisor review recommended within 24 hours.";
        if (score >= 30) return hits.Count > 1
            ? "Review all flagged reasons during the next shift handover."
            : hits[0].Recommendation;
        return "No action required.";
    }

    private static string ComputeItemFingerprint(Guid cashierId, decimal amount, string itemsJson)
    {
        var payload = $"{cashierId:N}|{amount:0.00}|{itemsJson}";
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(payload));
        return Convert.ToHexString(hash);
    }
}
