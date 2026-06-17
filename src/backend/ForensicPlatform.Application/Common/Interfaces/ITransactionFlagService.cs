using ForensicPlatform.Domain.Enums;

namespace ForensicPlatform.Application.Common.Interfaces;

public interface ITransactionFlagService
{
    Task<TransactionFlagResult> FlagPaymentAsync(
        Guid tenantId,
        Guid paymentId,
        string reason,
        TransactionFlagSource source,
        Guid? userId = null,
        AnalyticsEngineType? engineType = null,
        Guid? alertId = null,
        bool notifyLive = false,
        CancellationToken cancellationToken = default);

    Task<bool> UnflagPaymentAsync(
        Guid tenantId,
        Guid paymentId,
        Guid? userId = null,
        string? reason = null,
        CancellationToken cancellationToken = default);

    Task<int> SyncFlagsFromAlertsAsync(Guid tenantId, CancellationToken cancellationToken = default);

    Task<int> ScanImportedPaymentsAsync(
        Guid tenantId,
        TransactionFlagSource source,
        IEnumerable<Guid>? paymentIds = null,
        bool notifyLive = false,
        CancellationToken cancellationToken = default);
}

public record TransactionFlagResult(bool Success, string Message, Guid? FlagId = null);
