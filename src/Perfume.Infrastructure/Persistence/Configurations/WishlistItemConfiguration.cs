using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Perfume.Domain.Entities;
using Perfume.Infrastructure.Identity;

namespace Perfume.Infrastructure.Persistence.Configurations;

internal sealed class WishlistItemConfiguration : IEntityTypeConfiguration<WishlistItem>
{
    public void Configure(EntityTypeBuilder<WishlistItem> builder)
    {
        builder.ToTable("WishlistItems");
        builder.HasKey(w => w.Id);

        builder.HasIndex(w => new { w.UserId, w.PerfumeId }).IsUnique();

        builder.HasOne<AppUser>()
            .WithMany()
            .HasForeignKey(w => w.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne<PerfumeProduct>()
            .WithMany()
            .HasForeignKey(w => w.PerfumeId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
