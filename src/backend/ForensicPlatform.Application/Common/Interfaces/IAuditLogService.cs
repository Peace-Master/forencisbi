namespace ForensicPlatform.Application.Common.Interfaces;

public interface IAuditLogService
{
    Task LogAsync(
        Guid tenantId,
        Guid? userId,
        string action,
        string entityType,
        Guid? entityId,
        string? oldValues = null,
        string? newValues = null,
        string? ipAddress = null,
        CancellationToken cancellationToken = default);
}
