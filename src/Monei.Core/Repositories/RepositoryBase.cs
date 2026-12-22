using Monei.Core.Data;
using Microsoft.EntityFrameworkCore;

namespace Monei.Core.Repositories;

// Holds the CRUD operations shared by every repository.
// The entity type is enough for EF Core to pick the right table, so a subclass
// only adds the queries specific to that entity.
public abstract class RepositoryBase<TEntity, TKey> : IRepository<TEntity, TKey>
    where TEntity : class
{
    protected readonly IDbContextFactory<MoneiDbContext> factory;

    protected RepositoryBase(IDbContextFactory<MoneiDbContext> factory)
    {
        this.factory = factory;
    }

    public async Task<IReadOnlyList<TEntity>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        await using var context = factory.CreateDbContext();
        return await context.Set<TEntity>().AsNoTracking().ToListAsync(cancellationToken);
    }

    public async Task<TEntity?> GetByIdAsync(TKey id, CancellationToken cancellationToken = default)
    {
        // FindAsync looks the entity up by its primary key. The context is disposed right after,
        // so the caller gets the entity detached, exactly like GetAllAsync.
        await using var context = factory.CreateDbContext();
        return await context.Set<TEntity>().FindAsync([id], cancellationToken);
    }

    public async Task<TEntity> CreateAsync(TEntity entity, CancellationToken cancellationToken = default)
    {
        await using var context = factory.CreateDbContext();
        context.Set<TEntity>().Add(entity);
        await context.SaveChangesAsync(cancellationToken);
        return entity;
    }

    public async Task UpdateAsync(TEntity entity, CancellationToken cancellationToken = default)
    {
        await using var context = factory.CreateDbContext();
        context.Set<TEntity>().Update(entity);
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(TKey id, CancellationToken cancellationToken = default)
    {
        await using var context = factory.CreateDbContext();
        var entity = await context.Set<TEntity>().FindAsync([id], cancellationToken);
        if (entity is null)
        {
            return;
        }

        context.Set<TEntity>().Remove(entity);
        await context.SaveChangesAsync(cancellationToken);
    }
}
