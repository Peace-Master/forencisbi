using ForensicPlatform.Application.Features.Dashboard.Queries;
using Microsoft.EntityFrameworkCore;

namespace ForensicPlatform.Application.Common;

public static class DataSourceReadiness
{
    public static Task<bool> HasActiveDataSourceAsync(
        IApplicationDbContext db,
        Guid tenantId,
        CancellationToken cancellationToken = default) =>
        db.ErpConnections.AnyAsync(
            c => c.TenantId == tenantId && c.IsActive && !c.IsDeleted,
            cancellationToken);
}
