using System.Text.Json;
using ForensicPlatform.Application.Common;
using ForensicPlatform.Application.Common.Interfaces;
using ForensicPlatform.Application.Features.Dashboard.Queries;
using ForensicPlatform.Domain.Entities;
using ForensicPlatform.Domain.Enums;
using ForensicPlatform.Domain.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ForensicPlatform.API.Controllers;

[ApiController]
[Route("api/v1/pos")]
[Authorize]
public class PosFraudController(
    IApplicationDbContext db,
    IPosFraudDetectionService fraudService,
    ICurrentUserService currentUser) : ControllerBase
{
    [HttpPost("transactions")]
    public async Task<IActionResult> CompleteTransaction(
        [FromBody] CompletePosTransactionRequest request,
        CancellationToken cancellationToken)
    {
        if (currentUser.TenantId is null) return Unauthorized();
        if (string.IsNullOrWhiteSpace(request.TransactionNumber))
            return BadRequest(ApiResponse<object>.Fail("Transaction number is required."));

        var result = await fraudService.CompleteAndAnalyzeAsync(currentUser.TenantId.Value, request, cancellationToken);
        return Ok(ApiResponse<object>.Ok(ToAlertPayload(result)));
    }

    [HttpPost("cashier-login")]
    public async Task<IActionResult> CashierLogin(
        [FromBody] PosCashierLoginRequest request,
        CancellationToken cancellationToken)
    {
        if (currentUser.TenantId is null) return Unauthorized();
        await fraudService.RecordCashierLoginAsync(
            currentUser.TenantId.Value,
            request.CashierId,
            request.CashierName,
            request.DeviceId,
            request.Location,
            cancellationToken);
        return Ok(ApiResponse<object>.Ok(new { loggedIn = true }));
    }

    [HttpPost("cashier-logout")]
    public async Task<IActionResult> CashierLogout(
        [FromBody] PosCashierLogoutRequest request,
        CancellationToken cancellationToken)
    {
        if (currentUser.TenantId is null) return Unauthorized();
        await fraudService.LogoutCashierAsync(
            currentUser.TenantId.Value,
            request.CashierId,
            request.DeviceId,
            cancellationToken);
        return Ok(ApiResponse<object>.Ok(new { loggedOut = true }));
    }

    [HttpGet("fraud-alerts/summary")]
    public async Task<IActionResult> GetSummary(CancellationToken cancellationToken)
    {
        if (currentUser.TenantId is null) return Unauthorized();
        var tenantId = currentUser.TenantId.Value;

        var alerts = db.PosFraudAlerts.Where(a => a.TenantId == tenantId && !a.IsDeleted && !a.IsResolved);
        var high = await alerts.CountAsync(a => a.RiskLevel == PosRiskLevel.HighRisk, cancellationToken);
        var medium = await alerts.CountAsync(a => a.RiskLevel == PosRiskLevel.MediumRisk, cancellationToken);
        var low = await alerts.CountAsync(a => a.RiskLevel == PosRiskLevel.LowRisk, cancellationToken);
        var normalToday = await db.PosTransactions.CountAsync(t =>
            t.TenantId == tenantId && !t.IsDeleted && t.RiskLevel == PosRiskLevel.Normal &&
            t.ProcessedAt >= DateTime.UtcNow.Date, cancellationToken);

        return Ok(ApiResponse<object>.Ok(new
        {
            highRisk = high,
            mediumRisk = medium,
            lowRisk = low,
            normalToday,
            totalOpen = high + medium + low
        }));
    }

    [HttpGet("fraud-alerts")]
    public async Task<IActionResult> ListAlerts(
        [FromQuery] string? riskLevel,
        [FromQuery] bool? unresolvedOnly,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        if (currentUser.TenantId is null) return Unauthorized();
        var tenantId = currentUser.TenantId.Value;

        var query = db.PosFraudAlerts
            .Include(a => a.Transaction)
            .Where(a => a.TenantId == tenantId && !a.IsDeleted);

        if (unresolvedOnly != false)
            query = query.Where(a => !a.IsResolved);

        if (!string.IsNullOrWhiteSpace(riskLevel) &&
            Enum.TryParse<PosRiskLevel>(riskLevel, true, out var level))
            query = query.Where(a => a.RiskLevel == level);

        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(a => a.FraudScore)
            .ThenByDescending(a => a.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return Ok(ApiResponse<object>.Ok(new
        {
            items = items.Select(MapAlert),
            page,
            pageSize,
            total
        }));
    }

    [HttpGet("fraud-alerts/{id:guid}")]
    public async Task<IActionResult> GetAlert(Guid id, CancellationToken cancellationToken)
    {
        if (currentUser.TenantId is null) return Unauthorized();
        var alert = await db.PosFraudAlerts
            .Include(a => a.Transaction)
            .FirstOrDefaultAsync(a => a.Id == id && a.TenantId == currentUser.TenantId && !a.IsDeleted, cancellationToken);

        if (alert is null) return NotFound(ApiResponse<object>.Fail("Fraud alert not found."));
        return Ok(ApiResponse<object>.Ok(MapAlert(alert)));
    }

    [HttpGet("transactions/{id:guid}")]
    public async Task<IActionResult> GetTransaction(Guid id, CancellationToken cancellationToken)
    {
        if (currentUser.TenantId is null) return Unauthorized();
        var tx = await db.PosTransactions
            .FirstOrDefaultAsync(t => t.Id == id && t.TenantId == currentUser.TenantId && !t.IsDeleted, cancellationToken);

        if (tx is null) return NotFound(ApiResponse<object>.Fail("Transaction not found."));
        return Ok(ApiResponse<object>.Ok(MapTransaction(tx)));
    }

    [HttpPost("fraud-alerts/{id:guid}/review")]
    public async Task<IActionResult> MarkReviewed(Guid id, CancellationToken cancellationToken)
    {
        if (currentUser.TenantId is null || currentUser.UserId is null) return Unauthorized();

        var alert = await db.PosFraudAlerts.FirstOrDefaultAsync(
            a => a.Id == id && a.TenantId == currentUser.TenantId && !a.IsDeleted, cancellationToken);
        if (alert is null) return NotFound(ApiResponse<object>.Fail("Fraud alert not found."));

        alert.IsReviewed = true;
        alert.ReviewedByUserId = currentUser.UserId;
        alert.ReviewedAt = DateTime.UtcNow;
        alert.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);

        return Ok(ApiResponse<object>.Ok(new { alert.Id, alert.IsReviewed, alert.ReviewedAt }));
    }

    [HttpPost("fraud-alerts/{id:guid}/resolve")]
    public async Task<IActionResult> ResolveAlert(Guid id, CancellationToken cancellationToken)
    {
        if (currentUser.TenantId is null || currentUser.UserId is null) return Unauthorized();

        var alert = await db.PosFraudAlerts.FirstOrDefaultAsync(
            a => a.Id == id && a.TenantId == currentUser.TenantId && !a.IsDeleted, cancellationToken);
        if (alert is null) return NotFound(ApiResponse<object>.Fail("Fraud alert not found."));

        alert.IsResolved = true;
        alert.IsReviewed = true;
        alert.ResolvedByUserId = currentUser.UserId;
        alert.ResolvedAt = DateTime.UtcNow;
        alert.ReviewedAt ??= DateTime.UtcNow;
        alert.ReviewedByUserId ??= currentUser.UserId;
        alert.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);

        return Ok(ApiResponse<object>.Ok(new { alert.Id, alert.IsResolved, alert.ResolvedAt }));
    }

    private static object ToAlertPayload(PosFraudAnalysisResult result) => new
    {
        transactionId = result.TransactionId,
        transactionNumber = result.TransactionNumber,
        riskLevel = FormatRiskLevel(result.RiskLevel),
        fraudScore = result.FraudScore,
        reasons = result.Reasons,
        recommendation = result.Recommendation,
        timestamp = result.Timestamp,
        fraudAlertId = result.FraudAlertId
    };

    private static object MapAlert(PosFraudAlert alert)
    {
        var reasons = ParseReasons(alert.ReasonsJson);
        var tx = alert.Transaction;
        return new
        {
            id = alert.Id,
            transactionId = alert.PosTransactionId,
            transactionNumber = tx?.TransactionNumber,
            cashierId = tx?.CashierId,
            cashierName = tx?.CashierName,
            amount = tx?.Amount,
            kind = tx?.Kind.ToString(),
            riskLevel = FormatRiskLevel(alert.RiskLevel),
            fraudScore = alert.FraudScore,
            reasons,
            recommendation = alert.Recommendation,
            timestamp = alert.CreatedAt,
            processedAt = tx?.ProcessedAt,
            isReviewed = alert.IsReviewed,
            reviewedAt = alert.ReviewedAt,
            isResolved = alert.IsResolved,
            resolvedAt = alert.ResolvedAt
        };
    }

    private static object MapTransaction(PosTransaction tx) => new
    {
        tx.Id,
        tx.TransactionNumber,
        tx.CashierId,
        tx.CashierName,
        tx.CustomerId,
        tx.CustomerName,
        kind = tx.Kind.ToString(),
        tx.Amount,
        tx.SubTotal,
        tx.DiscountAmount,
        tx.DiscountPercent,
        tx.IsManualDiscount,
        tx.ManualPriceOverrideCount,
        paymentMethod = tx.PaymentMethod.ToString(),
        tx.CashAmount,
        tx.PaymentFailureCount,
        tx.ProcessingDurationSeconds,
        tx.DeviceId,
        tx.ItemsJson,
        tx.ProcessedAt,
        riskLevel = FormatRiskLevel(tx.RiskLevel),
        fraudScore = tx.FraudScore
    };

    private static IReadOnlyList<string> ParseReasons(string json)
    {
        try
        {
            return JsonSerializer.Deserialize<List<string>>(json) ?? [];
        }
        catch
        {
            return [];
        }
    }

    private static string FormatRiskLevel(PosRiskLevel level) => level switch
    {
        PosRiskLevel.HighRisk => "HIGH RISK",
        PosRiskLevel.MediumRisk => "MEDIUM RISK",
        PosRiskLevel.LowRisk => "LOW RISK",
        _ => "NORMAL"
    };
}

public record PosCashierLoginRequest(Guid CashierId, string CashierName, string DeviceId, string? Location);
public record PosCashierLogoutRequest(Guid CashierId, string DeviceId);
