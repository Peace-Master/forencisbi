using ForensicPlatform.Application.Common;
using ForensicPlatform.Domain.Interfaces;
using ForensicPlatform.Infrastructure.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;

namespace ForensicPlatform.API.Controllers;

[ApiController]
[Route("api/v1/live")]
[Authorize]
public class LiveNotificationsController(ICurrentUserService currentUser, IMemoryCache cache) : ControllerBase
{
    [HttpGet("notifications")]
    public ActionResult<ApiResponse<object>> GetRecentNotifications()
    {
        if (currentUser.TenantId is null) return Unauthorized();
        var items = CachedLiveNotificationPublisher.GetRecent(cache, currentUser.TenantId.Value);
        return Ok(ApiResponse<object>.Ok(items));
    }
}
