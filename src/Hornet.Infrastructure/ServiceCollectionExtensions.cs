using Hornet.Domain.Repositories;
using Hornet.Infrastructure.Data;
using Hornet.Infrastructure.Data.Repositories;
using Hornet.Infrastructure.Messaging.RabbitMQ;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Hornet.Infrastructure;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Database");
        var serverVersion = new MariaDbServerVersion(new Version(11, 0)); 

        services.AddDbContext<AppDbContext>(options =>
            options.UseMySql(connectionString, serverVersion));

        services.AddSingleton<IRabbitMqPublisher>(sp =>
            RabbitMqPublisher.CreateAsync(sp.GetRequiredService<IConfiguration>())
                .GetAwaiter()
                .GetResult());        
        services.AddSingleton<IRabbitMqConsumer, RabbitMqConsumer>();
        services.AddScoped<IHashRepository, HashRepository>();

        return services;
    }
}
