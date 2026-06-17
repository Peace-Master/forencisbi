using System.Security.Claims;
using ForensicPlatform.Domain.Interfaces;
using Microsoft.AspNetCore.Http;

namespace ForensicPlatform.Infrastructure.Services;

public class CurrentUserService(IHttpContextAccessor httpContextAccessor) : ICurrentUserService
{
    public Guid? UserId => Guid.TryParse(httpContextAccessor.HttpContext?.User?.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? httpContextAccessor.HttpContext?.User?.FindFirstValue("sub"), out var id) ? id : null;

    public Guid? TenantId => Guid.TryParse(httpContextAccessor.HttpContext?.User?.FindFirstValue("tenant_id"), out var id) ? id : null;

    public string? Email => httpContextAccessor.HttpContext?.User?.FindFirstValue(ClaimTypes.Email);

    public IReadOnlyList<string> Roles => httpContextAccessor.HttpContext?.User?
        .FindAll(ClaimTypes.Role).Select(c => c.Value).ToList() ?? [];

    public bool IsInRole(string role) => Roles.Contains(role);
}
