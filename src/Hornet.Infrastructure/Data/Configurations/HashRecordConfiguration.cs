using Hornet.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Hornet.Infrastructure.Data.Configurations;

public class HashRecordConfiguration : IEntityTypeConfiguration<HashRecord>
{
    public void Configure(EntityTypeBuilder<HashRecord> builder)
    {
        builder.ToTable("hashes");
        
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Sha1)
            .IsRequired()
            .HasMaxLength(40);

        builder.Property(x => x.Date)
            .HasColumnType("date")
            .IsRequired();
    }
}
