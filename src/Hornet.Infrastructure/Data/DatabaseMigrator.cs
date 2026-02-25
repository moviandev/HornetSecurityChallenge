using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Hornet.Infrastructure.Data;

public static class DatabaseMigrator
{
    public static async Task ApplyMigrationsAsync(this IHost host)
    {
        using var scope = host.Services.CreateScope();
        var services = scope.ServiceProvider;
        var context = services.GetRequiredService<AppDbContext>();
        var logger = services.GetRequiredService<ILogger<AppDbContext>>();

        int maxRetries = 5;
        int delaySeconds = 5;

        for (int i = 1; i <= maxRetries; i++)
        {
            try
            {
                logger.LogInformation("Attempting to apply migrations (Attempt {Attempt}/{MaxRetries})...", i, maxRetries);
                
                // This will create the database and all tables based on migration files
                await context.Database.MigrateAsync();
                
                logger.LogInformation("Migrations applied successfully.");
                return; // Exit if successful
            }
            catch (Exception ex)
            {
                if (i == maxRetries)
                {
                    logger.LogCritical(ex, "Could not apply migrations after {MaxRetries} attempts. The database might be down.", maxRetries);
                    throw;
                }

                logger.LogWarning("Database is not ready yet. Retrying in {Delay}s...", delaySeconds);
                await Task.Delay(TimeSpan.FromSeconds(delaySeconds));
            }
        }
    }
}