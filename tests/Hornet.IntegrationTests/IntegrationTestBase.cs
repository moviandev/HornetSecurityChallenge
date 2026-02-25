using Hornet.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Testcontainers.MariaDb;
using Testcontainers.RabbitMq;
using Xunit;

namespace Hornet.IntegrationTests;

public abstract class IntegrationTestBase : IAsyncLifetime
{
    protected readonly MariaDbContainer MariaDbContainer = new MariaDbBuilder("mariadb:11.2")
        .WithDatabase("hornet_db")
        .WithUsername("hornet_user")
        .WithPassword("hornet_pass")
        .Build();

    protected readonly RabbitMqContainer RabbitMqContainer = new RabbitMqBuilder("rabbitmq:3-management")
        .Build();

    public virtual async Task InitializeAsync()
    {
        await Task.WhenAll(
            MariaDbContainer.StartAsync(), 
            RabbitMqContainer.StartAsync()
        );
    }

    public virtual async Task DisposeAsync()
    {
        await Task.WhenAll(
            MariaDbContainer.DisposeAsync().AsTask(), 
            RabbitMqContainer.DisposeAsync().AsTask()
        );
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