using Microsoft.EntityFrameworkCore;
using Perfume.Application.Cart;
using Perfume.Application.Catalog;

namespace Perfume.Infrastructure.Persistence.Queries;

internal sealed class PerfumeQueries : IPerfumeQueries
{
    private const int MaxPageSize = 48;
    private const int MaxSearchLength = 100;

    private readonly AppDbContext _db;

    public PerfumeQueries(AppDbContext db) => _db = db;

    public async Task<PagedResult<PerfumeListItemDto>> SearchAsync(
        CatalogQuery query, CancellationToken ct = default)
    {
        var page = Math.Max(1, query.Page);
        var pageSize = Math.Clamp(query.PageSize, 1, MaxPageSize);

        var source =
            from p in _db.Perfumes.AsNoTracking()
            join b in _db.Brands.AsNoTracking() on p.BrandId equals b.Id
            where p.IsActive
            select new { p, b };

        if (query.Gender is { } gender)
            source = source.Where(x => x.p.Gender == gender);

        if (!string.IsNullOrWhiteSpace(query.Brand))
        {
            var brandSlug = query.Brand.Trim().ToLowerInvariant();
            source = source.Where(x => x.b.Slug == brandSlug);
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim();
            if (term.Length > MaxSearchLength) term = term[..MaxSearchLength];

            source = source.Where(x =>
                x.p.Name.Ar.Contains(term) || x.p.Name.En.Contains(term) ||
                x.b.Name.Ar.Contains(term) || x.b.Name.En.Contains(term));
        }

        var projected = source.Select(x => new PerfumeListItemDto
        {
            Id = x.p.Id,
            Slug = x.p.Slug,
            NameAr = x.p.Name.Ar,
            NameEn = x.p.Name.En,
            BrandSlug = x.b.Slug,
            BrandNameAr = x.b.Name.Ar,
            BrandNameEn = x.b.Name.En,
            Gender = x.p.Gender,
            Concentration = x.p.Concentration,
            MinPrice = x.p.Variants.Min(v => (decimal?)v.Price.Amount),
            Currency = x.p.Variants.Select(v => v.Price.Currency).FirstOrDefault(),
            CreatedAtUtc = x.p.CreatedAtUtc,
            ImageFileName = x.p.Images.OrderBy(i => i.SortOrder).Select(i => i.FileName).FirstOrDefault()
        });

        var total = await projected.CountAsync(ct);

        var ordered = query.Sort switch
        {
            CatalogSort.PriceAsc => projected.OrderBy(d => d.MinPrice).ThenBy(d => d.Id),
            CatalogSort.PriceDesc => projected.OrderByDescending(d => d.MinPrice).ThenBy(d => d.Id),
            CatalogSort.Name => projected.OrderBy(d => d.NameEn).ThenBy(d => d.Id),
            _ => projected.OrderByDescending(d => d.CreatedAtUtc).ThenBy(d => d.Id)
        };

        var items = await ordered
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return new PagedResult<PerfumeListItemDto>(items, page, pageSize, total);
    }

    public Task<PerfumeDetailsDto?> GetBySlugAsync(string slug, CancellationToken ct = default)
    {
        var normalized = slug.Trim().ToLowerInvariant();

        return (
            from p in _db.Perfumes.AsNoTracking()
            join b in _db.Brands.AsNoTracking() on p.BrandId equals b.Id
            where p.IsActive && p.Slug == normalized
            select new PerfumeDetailsDto
            {
                Id = p.Id,
                Slug = p.Slug,
                NameAr = p.Name.Ar,
                NameEn = p.Name.En,
                DescriptionAr = p.Description.Ar,
                DescriptionEn = p.Description.En,
                BrandSlug = b.Slug,
                BrandNameAr = b.Name.Ar,
                BrandNameEn = b.Name.En,
                Gender = p.Gender,
                Concentration = p.Concentration,
                Spin360 = p.Spin360,
                Images = p.Images.OrderBy(i => i.SortOrder).Select(i => i.FileName).ToList(),
                Variants = p.Variants
                    .OrderBy(v => v.SizeMl)
                    .Select(v => new VariantDto
                    {
                        Id = v.Id,
                        SizeMl = v.SizeMl,
                        Price = v.Price.Amount,
                        Currency = v.Price.Currency,
                        InStock = v.StockQuantity > 0
                    })
                    .ToList()
            }).FirstOrDefaultAsync(ct);
    }

    public async Task<IReadOnlyList<BrandDto>> GetBrandsAsync(CancellationToken ct = default) =>
        await (
            from b in _db.Brands.AsNoTracking()
            where _db.Perfumes.Any(p => p.BrandId == b.Id && p.IsActive)
            orderby b.Name.En
            select new BrandDto
            {
                Slug = b.Slug,
                NameAr = b.Name.Ar,
                NameEn = b.Name.En
            }).ToListAsync(ct);

    public async Task<IReadOnlyList<CartLineDto>> GetCartLinesAsync(
        IReadOnlyCollection<Guid> variantIds, CancellationToken ct = default)
    {
        if (variantIds.Count == 0)
            return Array.Empty<CartLineDto>();

        var ids = variantIds.ToList();

        return await (
            from p in _db.Perfumes.AsNoTracking()
            join b in _db.Brands.AsNoTracking() on p.BrandId equals b.Id
            from v in p.Variants
            where p.IsActive && ids.Contains(v.Id)
            select new CartLineDto
            {
                VariantId = v.Id,
                PerfumeSlug = p.Slug,
                NameAr = p.Name.Ar,
                NameEn = p.Name.En,
                BrandNameAr = b.Name.Ar,
                BrandNameEn = b.Name.En,
                SizeMl = v.SizeMl,
                UnitPrice = v.Price.Amount,
                Currency = v.Price.Currency,
                StockQuantity = v.StockQuantity,
                ImageFileName = p.Images.OrderBy(i => i.SortOrder).Select(i => i.FileName).FirstOrDefault()
            }).ToListAsync(ct);
    }
}
