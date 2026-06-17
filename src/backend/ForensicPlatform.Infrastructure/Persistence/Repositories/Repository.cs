using ForensicPlatform.Domain.Common;
using ForensicPlatform.Domain.Entities;
using ForensicPlatform.Domain.Interfaces;
using ForensicPlatform.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ForensicPlatform.Infrastructure.Persistence.Repositories;

public class Repository<T>(ApplicationDbContext context) : IRepository<T> where T : class
{
    protected readonly DbSet<T> DbSet = context.Set<T>();

    public async Task<T?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        await DbSet.FindAsync([id], cancellationToken);

    public async Task<IReadOnlyList<T>> GetAllAsync(CancellationToken cancellationToken = default) =>
        await DbSet.ToListAsync(cancellationToken);

    public async Task<T> AddAsync(T entity, CancellationToken cancellationToken = default)
    {
        await DbSet.AddAsync(entity, cancellationToken);
        return entity;
    }

    public Task UpdateAsync(T entity, CancellationToken cancellationToken = default)
    {
        DbSet.Update(entity);
        return Task.CompletedTask;
    }

    public Task DeleteAsync(T entity, CancellationToken cancellationToken = default)
    {
        if (entity is BaseEntity baseEntity)
        {
            baseEntity.IsDeleted = true;
            baseEntity.UpdatedAt = DateTime.UtcNow;
            DbSet.Update(entity);
        }
        else
        {
            DbSet.Remove(entity);
        }
        return Task.CompletedTask;
    }
}

public class UnitOfWork(ApplicationDbContext context) : IUnitOfWork
{
    public IRepository<Tenant> Tenants => new Repository<Tenant>(context);
    public IRepository<ApplicationUser> Users => new Repository<ApplicationUser>(context);
    public IRepository<Payment> Payments => new Repository<Payment>(context);
    public IRepository<Vendor> Vendors => new Repository<Vendor>(context);
    public IRepository<ForensicAlert> Alerts => new Repository<ForensicAlert>(context);
    public IRepository<InvestigationCase> Cases => new Repository<InvestigationCase>(context);
    public IRepository<ErpConnection> ErpConnections => new Repository<ErpConnection>(context);
    public IRepository<AuditLog> AuditLogs => new Repository<AuditLog>(context);

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) =>
        context.SaveChangesAsync(cancellationToken);

    public void Dispose() => context.Dispose();
}
