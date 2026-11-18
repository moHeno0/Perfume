using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Perfume.Application.Abstractions;
using Perfume.Domain.Entities;
using Perfume.Infrastructure.Identity;

namespace Perfume.Infrastructure.Persistence;

public sealed class AppDbContext
    : IdentityDbContext<AppUser, IdentityRole<Guid>, Guid>, IUnitOfWork
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Brand> Brands => Set<Brand>();
    public DbSet<PerfumeProduct> Perfumes => Set<PerfumeProduct>();
    public DbSet<PerfumeVariant> PerfumeVariants => Set<PerfumeVariant>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<WishlistItem> WishlistItems => Set<WishlistItem>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);

        // Ids are created in the domain (Guid.NewGuid). Telling EF the key is never generated makes it
        // INSERT new children added to an already-tracked parent instead of trying to UPDATE them.
        var domainEntities = modelBuilder.Model.GetEntityTypes()
            .Where(t => typeof(Perfume.Domain.Common.Entity).IsAssignableFrom(t.ClrType))
            .Select(t => t.ClrType)
            .ToList();

        foreach (var clrType in domainEntities)
            modelBuilder.Entity(clrType).Property(nameof(Perfume.Domain.Common.Entity.Id)).ValueGeneratedNever();
    }

    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            return await base.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            throw new ConcurrencyException("The data was modified by another request.", ex);
        }
        catch (DbUpdateException ex) when (ex.InnerException is Microsoft.Data.SqlClient.SqlException { Number: 2601 or 2627 })
        {
            // Unique index violation (e.g. two admins saved the same slug at the same moment).
            throw new ConcurrencyException("A unique value already exists.", ex);
        }
    }
}
