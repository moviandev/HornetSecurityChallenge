using Hornet.Domain.Entities;
using Hornet.Infrastructure.Data.Repositories;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Hornet.IntegrationTests.Infrastructure;

public class HashRepositoryTests : IntegrationTestBase
{
    [Fact]
    public async Task SaveHashWithAggregateAsync_ShouldPersistHashAndIncrementDailyCount()
    {
        await using var context = CreateContext();
        await context.Database.EnsureCreatedAsync();
        var repo = new HashRepository(context);
        var date = DateTime.UtcNow.Date;

        var record1 = new HashRecord { Sha1 = "hash_one", Date = date };
        var record2 = new HashRecord { Sha1 = "hash_two", Date = date };

        await repo.SaveHashWithAggregateAsync(record1, CancellationToken.None);
        await repo.SaveHashWithAggregateAsync(record2, CancellationToken.None);

        var totalHashes = await context.Hashes.CountAsync();
        Assert.Equal(2, totalHashes);

        var dailyCount = await context.DailyHashCounts.FirstOrDefaultAsync(x => x.Date == date);
        Assert.NotNull(dailyCount);
        Assert.Equal(2, dailyCount.Count);
    }

    [Fact]
    public async Task GetDailyCountsAsync_ShouldReturnDataInDescendingOrder()
    {
        await using var context = CreateContext();
        await context.Database.EnsureCreatedAsync();
        
        context.DailyHashCounts.AddRange(
            new DailyHashCount { Date = new DateTime(2026, 1, 1), Count = 10 },
            new DailyHashCount { Date = new DateTime(2026, 2, 1), Count = 20 }
        );
        await context.SaveChangesAsync();
        
        var repo = new HashRepository(context);

        var results = (await repo.GetDailyCountsAsync()).ToList();
        Assert.Equal(2, results.Count);
        Assert.Equal(new DateTime(2026, 2, 1), results[0].Date);
    }
}