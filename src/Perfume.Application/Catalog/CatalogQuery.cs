using Perfume.Domain.Enums;

namespace Perfume.Application.Catalog;

public enum CatalogSort
{
    Newest = 0,
    PriceAsc = 1,
    PriceDesc = 2,
    Name = 3
}

public sealed class CatalogQuery
{
    public string? Search { get; set; }
    public Gender? Gender { get; set; }
    public string? Brand { get; set; }
    public CatalogSort Sort { get; set; } = CatalogSort.Newest;
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 12;
}
