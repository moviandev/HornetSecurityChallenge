using Hornet.Domain.Entities;

namespace Hornet.Domain.Repositories;

public interface IHashRepository
{
    Task SaveHashWithAggregateAsync(HashRecord record, CancellationToken ct);
    Task<IEnumerable<DailyHashCount>> GetDailyCountsAsync(CancellationToken ct = default);
}
