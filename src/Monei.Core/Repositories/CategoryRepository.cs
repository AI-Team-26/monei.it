using Monei.Core.Data;
using Monei.Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace Monei.Core.Repositories;

public sealed class CategoryRepository : IRepository<Category, int>
{
    private readonly IDbContextFactory<MoneiDbContext> factory;

    public CategoryRepository(IDbContextFactory<MoneiDbContext> factory)
    {
        this.factory = factory;
    }

    public async Task<IReadOnlyList<Category>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        await using var context = factory.CreateDbContext();
        return await context.Categories.AsNoTracking().ToListAsync(cancellationToken);
    }

    public async Task<Category?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        await using var context = factory.CreateDbContext();
        return await context.Categories.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
    }

    public async Task<Category> CreateAsync(Category entity, CancellationToken cancellationToken = default)
    {
        await using var context = factory.CreateDbContext();
        context.Categories.Add(entity);
        await context.SaveChangesAsync(cancellationToken);
        return entity;
    }

    public async Task UpdateAsync(Category entity, CancellationToken cancellationToken = default)
    {
        await using var context = factory.CreateDbContext();
        context.Categories.Update(entity);
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        await using var context = factory.CreateDbContext();
        var entity = await context.Categories.FindAsync([id], cancellationToken);
        if (entity is null)
        {
            return;
        }

        context.Categories.Remove(entity);
        await context.SaveChangesAsync(cancellationToken);
    }
}
