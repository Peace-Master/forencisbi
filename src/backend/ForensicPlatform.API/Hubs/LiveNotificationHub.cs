using ForensicPlatform.Infrastructure.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace ForensicPlatform.API.Hubs;

[Authorize]
public class LiveNotificationHub : Hub
{
    public override async Task OnConnectedAsync()
    {
        var tenantId = Context.User?.FindFirst("tenant_id")?.Value;
        if (!string.IsNullOrWhiteSpace(tenantId))
            await Groups.AddToGroupAsync(Context.ConnectionId, TenantGroup(tenantId));

        await base.OnConnectedAsync();
    }

    public static string TenantGroup(string tenantId) => $"tenant-{tenantId}";
}

public class SignalRLiveNotificationPublisher(IHubContext<LiveNotificationHub> hub) : ILiveNotificationPublisher
{
    public Task PublishToTenantAsync(Guid tenantId, LiveNotificationMessage message, CancellationToken cancellationToken = default) =>
        hub.Clients.Group(LiveNotificationHub.TenantGroup(tenantId.ToString())).SendAsync("LiveNotification", message, cancellationToken);
}
