using Microsoft.EntityFrameworkCore;
using Perfume.Application.Catalog;

namespace Perfume.Infrastructure.Persistence.Queries;

internal sealed class AdminCatalogQueries : IAdminCatalogQueries
{
    private const int MaxPageSize = 50;
    private const int MaxSearchLength = 100;

    private readonly AppDbContext _db;

    public AdminCatalogQueries(AppDbContext db) => _db = db;

    public async Task<PagedResult<AdminProductListItemDto>> SearchProductsAsync(
        string? search, int page, int pageSize, CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, MaxPageSize);

        var source =
            from p in _db.Perfumes.AsNoTracking()
            join b in _db.Brands.AsNoTracking() on p.BrandId equals b.Id
            select new { p, b };

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            if (term.Length > MaxSearchLength) term = term[..MaxSearchLength];

            source = source.Where(x =>
                x.p.Name.Ar.Contains(term) || x.p.Name.En.Contains(term) ||
                x.p.Slug.Contains(term) ||
                x.b.Name.Ar.Contains(term) || x.b.Name.En.Contains(term));
        }

        var total = await source.CountAsync(ct);

        var items = await source
            .OrderByDescending(x => x.p.CreatedAtUtc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(x => new AdminProductListItemDto
            {
                Id = x.p.Id,
                Slug = x.p.Slug,
                NameAr = x.p.Name.Ar,
                NameEn = x.p.Name.En,
                BrandNameAr = x.b.Name.Ar,
                BrandNameEn = x.b.Name.En,
                IsActive = x.p.IsActive,
                VariantCount = x.p.Variants.Count(),
                TotalStock = x.p.Variants.Sum(v => (int?)v.StockQuantity) ?? 0,
                MinPrice = x.p.Variants.Min(v => (decimal?)v.Price.Amount),
                Currency = x.p.Variants.Select(v => v.Price.Currency).FirstOrDefault()
            })
            .ToListAsync(ct);

        return new PagedResult<AdminProductListItemDto>(items, page, pageSize, total);
    }

    public Task<AdminProductDto?> GetProductAsync(Guid id, CancellationToken ct = default) =>
        _db.Perfumes.AsNoTracking()
            .Where(p => p.Id == id)
            .Select(p => new AdminProductDto
            {
                Id = p.Id,
                Slug = p.Slug,
                NameAr = p.Name.Ar,
                NameEn = p.Name.En,
                DescriptionAr = p.Description.Ar,
                DescriptionEn = p.Description.En,
                BrandId = p.BrandId,
                Gender = p.Gender,
                Concentration = p.Concentration,
                IsActive = p.IsActive,
                Spin360 = p.Spin360,
                Images = p.Images
                    .OrderBy(i => i.SortOrder)
                    .Select(i => new AdminImageDto { Id = i.Id, FileName = i.FileName })
                    .ToList(),
                Variants = p.Variants
                    .OrderBy(v => v.SizeMl)
                    .Select(v => new AdminVariantDto
                    {
                        Id = v.Id,
                        SizeMl = v.SizeMl,
                        Price = v.Price.Amount,
                        Currency = v.Price.Currency,
                        StockQuantity = v.StockQuantity
                    })
                    .ToList()
            })
            .FirstOrDefaultAsync(ct);

    public async Task<IReadOnlyList<AdminBrandDto>> GetBrandsAsync(CancellationToken ct = default) =>
        await _db.Brands.AsNoTracking()
            .OrderBy(b => b.Name.En)
            .Select(b => new AdminBrandDto
            {
                Id = b.Id,
                Slug = b.Slug,
                NameAr = b.Name.Ar,
                NameEn = b.Name.En,
                ProductCount = _db.Perfumes.Count(p => p.BrandId == b.Id)
            })
            .ToListAsync(ct);

    public Task<AdminBrandDto?> GetBrandAsync(Guid id, CancellationToken ct = default) =>
        _db.Brands.AsNoTracking()
            .Where(b => b.Id == id)
            .Select(b => new AdminBrandDto
            {
                Id = b.Id,
                Slug = b.Slug,
                NameAr = b.Name.Ar,
                NameEn = b.Name.En,
                ProductCount = _db.Perfumes.Count(p => p.BrandId == b.Id)
            })
            .FirstOrDefaultAsync(ct);
}
