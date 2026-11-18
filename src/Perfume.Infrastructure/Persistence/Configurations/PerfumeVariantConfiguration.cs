using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Perfume.Domain.Entities;

namespace Perfume.Infrastructure.Persistence.Configurations;

internal sealed class PerfumeVariantConfiguration : IEntityTypeConfiguration<PerfumeVariant>
{
    public void Configure(EntityTypeBuilder<PerfumeVariant> builder)
    {
        builder.ToTable("PerfumeVariants");
        builder.HasKey(v => v.Id);

        builder.HasIndex(v => new { v.PerfumeId, v.SizeMl }).IsUnique();

        // Optimistic concurrency: prevents two orders from taking the same last item.
        builder.Property<byte[]>("RowVersion").IsRowVersion();

        builder.ComplexProperty(v => v.Price, p =>
        {
            p.Property(x => x.Amount).HasColumnName("PriceAmount").HasPrecision(18, 2);
            p.Property(x => x.Currency).HasColumnName("PriceCurrency").HasMaxLength(3);
        });
    }
}
