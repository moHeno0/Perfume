namespace Perfume.Application.Catalog;

/// <summary>Admin-only read side. Callers must be authorized with the AdminOnly policy.</summary>
public interface IAdminCatalogQueries
{
    Task<PagedResult<AdminProductListItemDto>> SearchProductsAsync(
        string? search, int page, int pageSize, CancellationToken ct = default);

    Task<AdminProductDto?> GetProductAsync(Guid id, CancellationToken ct = default);

    Task<IReadOnlyList<AdminBrandDto>> GetBrandsAsync(CancellationToken ct = default);

    Task<AdminBrandDto?> GetBrandAsync(Guid id, CancellationToken ct = default);
}
