using Hornet.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Testcontainers.MariaDb;
using Xunit;

namespace Hornet.IntegrationTests;

public abstract class IntegrationTestBase : IAsyncLifetime
{
    protected readonly MariaDbContainer MariaDbContainer = new MariaDbBuilder("mariadb:11.2")
        .WithDatabase("hornet_db")
        .WithUsername("hornet_user")
        .WithPassword("hornet_pass")
        .Build();

    public virtual async Task InitializeAsync()
    {
        await MariaDbContainer.StartAsync();
    }

    public virtual async Task DisposeAsync()
    {
        await MariaDbContainer.DisposeAsync().AsTask();
    }

    // Helper to get a clean DbContext for every test
    protected AppDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseMySql(
                MariaDbContainer.GetConnectionString(), 
                ServerVersion.AutoDetect(MariaDbContainer.GetConnectionString()))
            .Options;
            
        return new AppDbContext(options);
    }
}