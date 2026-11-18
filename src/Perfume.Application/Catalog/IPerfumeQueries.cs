using Perfume.Application.Cart;

namespace Perfume.Application.Catalog;

/// <summary>Read-side queries for the storefront (no tracking, projected to DTOs).</summary>
public interface IPerfumeQueries
{
    Task<PagedResult<PerfumeListItemDto>> SearchAsync(CatalogQuery query, CancellationToken ct = default);
    Task<PerfumeDetailsDto?> GetBySlugAsync(string slug, CancellationToken ct = default);
    Task<IReadOnlyList<BrandDto>> GetBrandsAsync(CancellationToken ct = default);

    /// <summary>Current price/stock for variants of published perfumes only.</summary>
    Task<IReadOnlyList<CartLineDto>> GetCartLinesAsync(
        IReadOnlyCollection<Guid> variantIds, CancellationToken ct = default);
}
