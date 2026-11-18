using Perfume.Application.Catalog;

namespace Perfume.Web.Models;

public sealed record HomeViewModel(
    IReadOnlyList<PerfumeListItemDto> Latest,
    IReadOnlyList<BrandDto> Brands);
