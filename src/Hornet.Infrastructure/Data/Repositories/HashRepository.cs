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

    public async Task<IEnumerable<DailyHashCount>> GetDailyCountsAsync()
    {
        return await _context.DailyHashCounts
            .OrderByDescending(x => x.Date)
            .ToListAsync();    
    }

    public async Task SaveHashWithAggregateAsync(HashRecord record, CancellationToken ct)
    {
        var strategy = _context.Database.CreateExecutionStrategy();

        await strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await _context.Database.BeginTransactionAsync(ct);
            try
            {
                _context.Hashes.Add(record);
                await _context.SaveChangesAsync(ct);

                var sql = @"
                    INSERT INTO DailyHashCounts (Date, Count) 
                    VALUES ({0}, 1) 
                    ON DUPLICATE KEY UPDATE Count = Count + 1;";

                await _context.Database.ExecuteSqlRawAsync(sql, [record.Date], ct);
                
                await transaction.CommitAsync(ct);
            }
            catch
            {
                await transaction.RollbackAsync(ct);
                throw;
            }
        });
    }
}
