using Hornet.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Hornet.Infrastructure.Data.Configurations;

public class DailyHashCountConfiguration : IEntityTypeConfiguration<DailyHashCount>
{
    public void Configure(EntityTypeBuilder<DailyHashCount> builder)
    {
        builder.ToTable("dailyHashCounts");
        
        builder.HasKey(x => x.Date);
        
        builder.Property(x => x.Date)
            .HasColumnType("date");
        
        builder.Property(x => x.Count)
            .IsRequired()
            .HasDefaultValue(0);
    }
}
