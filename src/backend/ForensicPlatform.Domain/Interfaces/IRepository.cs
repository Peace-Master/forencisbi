using ForensicPlatform.Domain.Entities;
using ForensicPlatform.Domain.Enums;

namespace ForensicPlatform.Domain.Interfaces;

public interface IRepository<T> where T : class
{
    Task<T?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<T>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<T> AddAsync(T entity, CancellationToken cancellationToken = default);
    Task UpdateAsync(T entity, CancellationToken cancellationToken = default);
    Task DeleteAsync(T entity, CancellationToken cancellationToken = default);
}

public interface IUnitOfWork : IDisposable
{
    IRepository<Tenant> Tenants { get; }
    IRepository<ApplicationUser> Users { get; }
    IRepository<Payment> Payments { get; }
    IRepository<Vendor> Vendors { get; }
    IRepository<ForensicAlert> Alerts { get; }
    IRepository<InvestigationCase> Cases { get; }
    IRepository<ErpConnection> ErpConnections { get; }
    IRepository<AuditLog> AuditLogs { get; }
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}

public interface ICurrentUserService
{
    Guid? UserId { get; }
    Guid? TenantId { get; }
    string? Email { get; }
    IReadOnlyList<string> Roles { get; }
    bool IsInRole(string role);
}

public interface IJwtTokenService
{
    string GenerateAccessToken(ApplicationUser user, IEnumerable<string> roles);
    RefreshToken GenerateRefreshToken(Guid userId, string ipAddress);
    Task<ApplicationUser?> ValidateRefreshTokenAsync(string token, CancellationToken cancellationToken = default);
}

public interface IAnalyticsService
{
    Task<AnalyticsRunResult> RunEngineAsync(Guid tenantId, AnalyticsEngineType engineType, CancellationToken cancellationToken = default);
}

public record AnalyticsRunResult(int FindingsCount, string SummaryJson, IReadOnlyList<AlertFinding> Alerts);

public record AlertFinding(
    string Title,
    string Description,
    string Severity,
    string? EntityType,
    Guid? EntityId,
    decimal? RiskScore,
    string? MetadataJson);
