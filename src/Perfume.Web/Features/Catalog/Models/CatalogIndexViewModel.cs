using Perfume.Application.Catalog;

namespace Perfume.Web.Features.Catalog.Models;

public sealed record CatalogIndexViewModel(
    CatalogQuery Query,
    PagedResult<PerfumeListItemDto> Result,
    IReadOnlyList<BrandDto> Brands);
