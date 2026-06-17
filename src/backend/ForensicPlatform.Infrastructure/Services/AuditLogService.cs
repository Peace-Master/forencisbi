using ForensicPlatform.Application.Common.Interfaces;
using ForensicPlatform.Domain.Entities;
using ForensicPlatform.Infrastructure.Persistence;
using Microsoft.Extensions.Logging;

namespace ForensicPlatform.Infrastructure.Services;

public class AuditLogService(ApplicationDbContext db) : IAuditLogService{
    public async Task LogAsync(Guid tenantId, Guid? userId, string action, string entityType, Guid? entityId, string? oldValues = null, string? newValues = null, string? ipAddress = null, CancellationToken cancellationToken = default)
    {
        db.AuditLogs.Add(new AuditLog
        {
            TenantId = tenantId,
            UserId = userId,
            Action = action,
            EntityType = entityType,
            EntityId = entityId,
            OldValues = oldValues,
            NewValues = newValues,
            IpAddress = ipAddress,
            Timestamp = DateTime.UtcNow
        });
        await db.SaveChangesAsync(cancellationToken);
    }
}
