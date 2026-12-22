using Monei.Core.Data;
using Monei.Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace Monei.Core.Repositories;

public sealed class CategoryRepository : RepositoryBase<Category, int>
{
    public CategoryRepository(IDbContextFactory<MoneiDbContext> factory) : base(factory)
    {
    }
}
