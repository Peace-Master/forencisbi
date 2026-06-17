namespace ForensicPlatform.Application.Common.Interfaces;

public interface IAutoAnalyticsService
{
    Task<AutoAnalyticsResult> RunAllEnginesAsync(Guid tenantId, CancellationToken cancellationToken = default);
}

public record AutoAnalyticsEngineResult(string Engine, int FindingsCount, bool Success, string? Error);

public record AutoAnalyticsResult(
    int TotalFindings,
    int EnginesRun,
    IReadOnlyList<AutoAnalyticsEngineResult> Results);
