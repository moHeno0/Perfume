using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Perfume.Domain.Entities;

namespace Perfume.Infrastructure.Persistence.Configurations;

internal sealed class BrandConfiguration : IEntityTypeConfiguration<Brand>
{
    public void Configure(EntityTypeBuilder<Brand> builder)
    {
        builder.ToTable("Brands");
        builder.HasKey(b => b.Id);

        builder.Property(b => b.Slug).HasMaxLength(100).IsRequired();
        builder.HasIndex(b => b.Slug).IsUnique();

        builder.ComplexProperty(b => b.Name, n =>
        {
            n.Property(x => x.Ar).HasColumnName("NameAr").HasMaxLength(200).IsRequired();
            n.Property(x => x.En).HasColumnName("NameEn").HasMaxLength(200).IsRequired();
        });
    }
}