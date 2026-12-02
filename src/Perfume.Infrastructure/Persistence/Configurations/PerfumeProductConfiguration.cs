using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Perfume.Domain.Entities;

namespace Perfume.Infrastructure.Persistence.Configurations;

internal sealed class PerfumeProductConfiguration : IEntityTypeConfiguration<PerfumeProduct>
{
    public void Configure(EntityTypeBuilder<PerfumeProduct> builder)
    {
        builder.ToTable("Perfumes");
        builder.HasKey(p => p.Id);

        builder.Property(p => p.Slug).HasMaxLength(150).IsRequired();
        builder.HasIndex(p => p.Slug).IsUnique();

        builder.Property(p => p.Gender).HasConversion<int>();
        builder.Property(p => p.Concentration).HasConversion<int>();

        builder.ComplexProperty(p => p.Name, n =>
        {
            n.Property(x => x.Ar).HasColumnName("NameAr").HasMaxLength(200).IsRequired();
            n.Property(x => x.En).HasColumnName("NameEn").HasMaxLength(200).IsRequired();
        });

        builder.ComplexProperty(p => p.Description, d =>
        {
            d.Property(x => x.Ar).HasColumnName("DescriptionAr").HasMaxLength(1000).IsRequired();
            d.Property(x => x.En).HasColumnName("DescriptionEn").HasMaxLength(1000).IsRequired();
        });

        builder.HasOne<Brand>()
            .WithMany()
            .HasForeignKey(p => p.BrandId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(p => p.BrandId);

        builder.HasMany(p => p.Variants)
            .WithOne()
            .HasForeignKey(v => v.PerfumeId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(p => p.Variants)
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasMany(p => p.Images)
            .WithOne()
            .HasForeignKey(i => i.PerfumeId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(p => p.Images)
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
