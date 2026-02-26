using Hornet.Domain.Entities;
using Hornet.Domain.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Hornet.Infrastructure.Data.Repositories;

public class HashRepository : IHashRepository
{
    private readonly AppDbContext _context;

    public HashRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<IEnumerable<DailyHashCount>> GetDailyCountsAsync(CancellationToken ct = default)
    {
        return await _context.DailyHashCounts
            .OrderByDescending(x => x.Date)
            .ToListAsync(ct);    
    }

    public async Task SaveHashWithAggregateAsync(HashRecord record, CancellationToken ct)
    {
        await using var transaction = await _context.Database.BeginTransactionAsync(ct);
        try
        {
            _context.Hashes.Add(record);
            await _context.SaveChangesAsync(ct);

            await _context.Database.ExecuteSqlRawAsync(
                "INSERT INTO dailyHashCounts (Date, Count) VALUES ({0}, 1) ON DUPLICATE KEY UPDATE Count = Count + 1",
                [record.Date], ct);

            await transaction.CommitAsync(ct);
        }
        catch
        {
            await transaction.RollbackAsync(ct);
            throw;
        }
    }
}
