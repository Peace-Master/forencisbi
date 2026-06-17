using ForensicPlatform.Domain.Entities;

namespace ForensicPlatform.Application.Common.Interfaces;

public interface INotificationService
{
    Task SendAlertAsync(ForensicAlert alert, CancellationToken cancellationToken = default);

    Task SendAnalyticsSummaryAsync(
        Guid tenantId,
        Guid runId,
        IReadOnlyList<ForensicAlert> alerts,
        CancellationToken cancellationToken = default);

    Task SendLiveNotificationAsync(
        Guid tenantId,
        string type,
        string title,
        string message,
        string severity,
        CancellationToken cancellationToken = default);

    Task SendPosFraudAlertAsync(
        Guid tenantId,
        PosFraudAlert alert,
        string transactionNumber,
        CancellationToken cancellationToken = default);
}
