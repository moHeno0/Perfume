using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Perfume.Domain.Entities;
using Perfume.Infrastructure.Identity;

namespace Perfume.Infrastructure.Persistence.Configurations;

internal sealed class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> builder)
    {
        builder.ToTable("Orders");
        builder.HasKey(o => o.Id);

        // Optimistic concurrency: two admins changing the same order cannot both succeed.
        builder.Property<byte[]>("RowVersion").IsRowVersion();

        builder.Property(o => o.OrderNumber).HasMaxLength(32).IsRequired();
        builder.HasIndex(o => o.OrderNumber).IsUnique();
        builder.HasIndex(o => o.UserId);

        builder.Property(o => o.Status).HasConversion<int>();
        builder.Property(o => o.PaymentMethod).HasConversion<int>();
        builder.Property(o => o.PaymentStatus).HasConversion<int>();
        builder.Property(o => o.PaymentProviderOrderId).HasMaxLength(64);
        builder.Property(o => o.PaymentTransactionId).HasMaxLength(64);
        builder.HasIndex(o => o.PaymentProviderOrderId);
        builder.Property(o => o.Currency).HasMaxLength(3).IsRequired();
        builder.Property(o => o.Subtotal).HasPrecision(18, 2);
        builder.Property(o => o.ShippingFee).HasPrecision(18, 2);
        builder.Property(o => o.Total).HasPrecision(18, 2);

        builder.ComplexProperty(o => o.ShippingAddress, a =>
        {
            a.Property(x => x.FullName).HasColumnName("ShipFullName").HasMaxLength(100).IsRequired();
            a.Property(x => x.Phone).HasColumnName("ShipPhone").HasMaxLength(20).IsRequired();
            a.Property(x => x.Governorate).HasColumnName("ShipGovernorate").HasMaxLength(50).IsRequired();
            a.Property(x => x.City).HasColumnName("ShipCity").HasMaxLength(80).IsRequired();
            a.Property(x => x.AddressLine).HasColumnName("ShipAddressLine").HasMaxLength(250).IsRequired();
            a.Property(x => x.Notes).HasColumnName("ShipNotes").HasMaxLength(500);
        });

        builder.HasOne<AppUser>()
            .WithMany()
            .HasForeignKey(o => o.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(o => o.Items)
            .WithOne()
            .HasForeignKey(i => i.OrderId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(o => o.Items)
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
