using Microsoft.EntityFrameworkCore;
using Perfume.Application.Catalog;
using Perfume.Application.Wishlist;

namespace Perfume.Infrastructure.Persistence.Queries;

internal sealed class WishlistQueries : IWishlistQueries
{
    private readonly AppDbContext _db;

    public WishlistQueries(AppDbContext db) => _db = db;

    public async Task<IReadOnlyList<Guid>> GetFavoriteIdsAsync(Guid userId, CancellationToken ct = default) =>
        await _db.WishlistItems.AsNoTracking()
            .Where(w => w.UserId == userId)
            .Select(w => w.PerfumeId)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<PerfumeListItemDto>> GetItemsAsync(Guid userId, CancellationToken ct = default) =>
        await (
            from w in _db.WishlistItems.AsNoTracking()
            join p in _db.Perfumes.AsNoTracking() on w.PerfumeId equals p.Id
            join b in _db.Brands.AsNoTracking() on p.BrandId equals b.Id
            where w.UserId == userId && p.IsActive
            orderby w.CreatedAtUtc descending
            select new PerfumeListItemDto
            {
                Id = p.Id,
                Slug = p.Slug,
                NameAr = p.Name.Ar,
                NameEn = p.Name.En,
                BrandSlug = b.Slug,
                BrandNameAr = b.Name.Ar,
                BrandNameEn = b.Name.En,
                Gender = p.Gender,
                Concentration = p.Concentration,
                MinPrice = p.Variants.Min(v => (decimal?)v.Price.Amount),
                Currency = p.Variants.Select(v => v.Price.Currency).FirstOrDefault(),
                CreatedAtUtc = p.CreatedAtUtc,
                ImageFileName = p.Images.OrderBy(i => i.SortOrder).Select(i => i.FileName).FirstOrDefault()
            })
            .Take(WishlistService.MaxItems)
            .ToListAsync(ct);
}
