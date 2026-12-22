using Monei.Core.Data;
using Monei.Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace Monei.Core.Repositories;

public sealed class SubcategoryRepository : RepositoryBase<Subcategory, int>
{
    public SubcategoryRepository(IDbContextFactory<MoneiDbContext> factory) : base(factory)
    {
    }
}
