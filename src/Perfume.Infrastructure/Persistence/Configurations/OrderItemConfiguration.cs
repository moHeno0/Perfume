using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Perfume.Domain.Entities;

namespace Perfume.Infrastructure.Persistence.Configurations;

internal sealed class OrderItemConfiguration : IEntityTypeConfiguration<OrderItem>
{
    public void Configure(EntityTypeBuilder<OrderItem> builder)
    {
        builder.ToTable("OrderItems");
        builder.HasKey(i => i.Id);

        builder.Property(i => i.PerfumeNameAr).HasMaxLength(200).IsRequired();
        builder.Property(i => i.PerfumeNameEn).HasMaxLength(200).IsRequired();
        builder.Property(i => i.BrandNameAr).HasMaxLength(200).IsRequired();
        builder.Property(i => i.BrandNameEn).HasMaxLength(200).IsRequired();
        builder.Property(i => i.UnitPrice).HasPrecision(18, 2);

        // Not a foreign key on purpose: order history must survive if a variant is deleted later.
        builder.HasIndex(i => i.VariantId);
    }
}
