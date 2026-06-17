using ForensicPlatform.Application.Common;
using ForensicPlatform.Domain.Interfaces;
using ForensicPlatform.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ForensicPlatform.API.Controllers;

[ApiController]
[Route("api/v1/audit-trail")]
[Authorize]
public class AuditTrailController(ApplicationDbContext db, ICurrentUserService currentUser) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAuditTrail(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50,
        [FromQuery] string? entityType = null,
        [FromQuery] string? action = null,
        CancellationToken cancellationToken = default)
    {
        if (currentUser.TenantId is null) return Unauthorized();

        var query = db.AuditLogs.Where(a => a.TenantId == currentUser.TenantId && !a.IsDeleted);
        if (!string.IsNullOrWhiteSpace(entityType))
            query = query.Where(a => a.EntityType == entityType);
        if (!string.IsNullOrWhiteSpace(action))
            query = query.Where(a => a.Action.Contains(action));

        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(a => a.Timestamp)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(a => new
            {
                a.Id,
                a.Action,
                a.EntityType,
                a.EntityId,
                a.OldValues,
                a.NewValues,
                a.UserId,
                a.IpAddress,
                a.Timestamp
            })
            .ToListAsync(cancellationToken);

        return Ok(ApiResponse<object>.Ok(new { items, page, pageSize, total }));
    }

    [HttpGet("summary")]
    public async Task<IActionResult> GetSummary(CancellationToken cancellationToken)
    {
        if (currentUser.TenantId is null) return Unauthorized();
        var tenantId = currentUser.TenantId.Value;

        var recent = await db.AuditLogs
            .Where(a => a.TenantId == tenantId && !a.IsDeleted)
            .OrderByDescending(a => a.Timestamp)
            .Take(10)
            .Select(a => new { a.Action, a.EntityType, a.NewValues, a.Timestamp })
            .ToListAsync(cancellationToken);

        var counts = await db.AuditLogs
            .Where(a => a.TenantId == tenantId && !a.IsDeleted)
            .GroupBy(a => a.Action)
            .Select(g => new { action = g.Key, count = g.Count() })
            .OrderByDescending(x => x.count)
            .Take(8)
            .ToListAsync(cancellationToken);

        var flaggedCount = await db.Payments.CountAsync(p => p.TenantId == tenantId && p.IsFlagged && !p.IsDeleted, cancellationToken);

        return Ok(ApiResponse<object>.Ok(new { recent, counts, flaggedTransactions = flaggedCount }));
    }
}
