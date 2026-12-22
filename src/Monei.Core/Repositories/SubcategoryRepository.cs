using Monei.Core.Data;
using Monei.Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace Monei.Core.Repositories;

public sealed class SubcategoryRepository : IRepository<Subcategory, int>
{
    private readonly IDbContextFactory<MoneiDbContext> factory;

    public SubcategoryRepository(IDbContextFactory<MoneiDbContext> factory)
    {
        this.factory = factory;
    }

    public async Task<IReadOnlyList<Subcategory>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        await using var context = factory.CreateDbContext();
        return await context.Subcategories.AsNoTracking().ToListAsync(cancellationToken);
    }

    public async Task<Subcategory?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        await using var context = factory.CreateDbContext();
        return await context.Subcategories.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
    }

    public async Task<Subcategory> CreateAsync(Subcategory entity, CancellationToken cancellationToken = default)
    {
        await using var context = factory.CreateDbContext();
        context.Subcategories.Add(entity);
        await context.SaveChangesAsync(cancellationToken);
        return entity;
    }

    public async Task UpdateAsync(Subcategory entity, CancellationToken cancellationToken = default)
    {
        await using var context = factory.CreateDbContext();
        context.Subcategories.Update(entity);
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        await using var context = factory.CreateDbContext();
        var entity = await context.Subcategories.FindAsync([id], cancellationToken);
        if (entity is null)
        {
            return;
        }

        context.Subcategories.Remove(entity);
        await context.SaveChangesAsync(cancellationToken);
    }
}
