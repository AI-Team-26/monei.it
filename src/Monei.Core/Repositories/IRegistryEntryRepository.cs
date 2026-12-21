using Monei.Core.Entities;

namespace Monei.Core.Repositories;

public interface IRegistryEntryRepository : IRepository<RegistryEntry, int>
{
    Task<IReadOnlyList<RegistryEntry>> GetByDateRangeAsync(DateTime start, DateTime end, CancellationToken cancellationToken = default);
}
