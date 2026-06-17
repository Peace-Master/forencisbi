namespace ForensicPlatform.Application.Common.Interfaces;

public record SystemDataResetResult(
    bool Success,
    string Message,
    IReadOnlyDictionary<string, int> DeletedCounts);

public interface ISystemDataResetService
{
    Task<SystemDataResetResult> ResetOperationalDataAsync(
        Guid? tenantId = null,
        CancellationToken cancellationToken = default);
}
