using ForensicPlatform.Infrastructure.Services;
using Microsoft.Extensions.Caching.Memory;

namespace ForensicPlatform.Infrastructure.Services;

public class CachedLiveNotificationPublisher(IMemoryCache cache, ILiveNotificationPublisher inner) : ILiveNotificationPublisher
{
    private static string CacheKey(Guid tenantId) => $"live-notifications:{tenantId}";

    public async Task PublishToTenantAsync(Guid tenantId, LiveNotificationMessage message, CancellationToken cancellationToken = default)
    {
        var list = cache.GetOrCreate(CacheKey(tenantId), _ => new List<LiveNotificationMessage>())!;
        list.Insert(0, message);
        if (list.Count > 50) list.RemoveAt(list.Count - 1);
        cache.Set(CacheKey(tenantId), list, TimeSpan.FromHours(24));

        await inner.PublishToTenantAsync(tenantId, message, cancellationToken);
    }

    public static IReadOnlyList<LiveNotificationMessage> GetRecent(IMemoryCache cache, Guid tenantId) =>
        cache.GetOrCreate(CacheKey(tenantId), _ => new List<LiveNotificationMessage>())!;
}
