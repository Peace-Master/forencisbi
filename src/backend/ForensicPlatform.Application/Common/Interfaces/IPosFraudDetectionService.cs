using ForensicPlatform.Domain.Entities;
using ForensicPlatform.Domain.Enums;

namespace ForensicPlatform.Application.Common.Interfaces;

public record PosFraudRuleHit(
    string Reason,
    string Recommendation,
    int Points);

public record PosFraudAnalysisResult(
    Guid TransactionId,
    string TransactionNumber,
    PosRiskLevel RiskLevel,
    int FraudScore,
    IReadOnlyList<string> Reasons,
    string Recommendation,
    DateTime Timestamp,
    Guid? FraudAlertId);

public record CompletePosTransactionRequest(
    string TransactionNumber,
    Guid CashierId,
    string CashierName,
    PosTransactionKind Kind,
    decimal Amount,
    decimal SubTotal,
    decimal DiscountAmount,
    decimal DiscountPercent,
    bool IsManualDiscount,
    int ManualPriceOverrideCount,
    PosPaymentMethod PaymentMethod,
    decimal CashAmount,
    int PaymentFailureCount,
    int ProcessingDurationSeconds,
    string? DeviceId,
    string? LoginLocation,
    Guid? CustomerId,
    string? CustomerName,
    string ItemsJson,
    DateTime? ProcessedAt);

public interface IPosFraudDetectionService
{
    Task<PosStoreSettings> GetOrCreateSettingsAsync(Guid tenantId, CancellationToken cancellationToken = default);
    Task<PosFraudAnalysisResult> CompleteAndAnalyzeAsync(Guid tenantId, CompletePosTransactionRequest request, CancellationToken cancellationToken = default);
    Task RecordCashierLoginAsync(Guid tenantId, Guid cashierId, string cashierName, string deviceId, string? location, CancellationToken cancellationToken = default);
    Task LogoutCashierAsync(Guid tenantId, Guid cashierId, string deviceId, CancellationToken cancellationToken = default);
}
