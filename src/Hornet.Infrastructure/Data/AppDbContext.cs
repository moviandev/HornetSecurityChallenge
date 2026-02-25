namespace Hornet.Infrastructure.Data;

using System.Reflection;
using Microsoft.EntityFrameworkCore;
using Hornet.Domain.Entities;

public class AppDbContext : DbContext
{
    public DbSet<HashRecord> Hashes => Set<HashRecord>();
    public DbSet<DailyHashCount> DailyHashCounts => Set<DailyHashCount>();

    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(Assembly.GetExecutingAssembly());        
        base.OnModelCreating(modelBuilder);
    }
}
