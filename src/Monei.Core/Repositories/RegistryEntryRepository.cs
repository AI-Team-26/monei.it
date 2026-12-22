using Monei.Core.Data;
using Monei.Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace Monei.Core.Repositories;

public sealed class RegistryEntryRepository : RepositoryBase<RegistryEntry, int>, IRegistryEntryRepository
{
    public RegistryEntryRepository(IDbContextFactory<MoneiDbContext> factory) : base(factory)
    {
    }

    public async Task<IReadOnlyList<RegistryEntry>> GetByDateRangeAsync(DateTime start, DateTime end, CancellationToken cancellationToken = default)
    {
        await using var context = factory.CreateDbContext();
        return await context.RegistryEntries.AsNoTracking().Where(x => x.Date >= start && x.Date <= end).ToListAsync(cancellationToken);
    }
}
