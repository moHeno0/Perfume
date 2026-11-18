using Perfume.Domain.Enums;

namespace Perfume.Application.Catalog;

public sealed class PerfumeListItemDto
{
    public Guid Id { get; set; }
    public string Slug { get; set; } = string.Empty;
    public string NameAr { get; set; } = string.Empty;
    public string NameEn { get; set; } = string.Empty;
    public string BrandSlug { get; set; } = string.Empty;
    public string BrandNameAr { get; set; } = string.Empty;
    public string BrandNameEn { get; set; } = string.Empty;
    public Gender Gender { get; set; }
    public Concentration Concentration { get; set; }
    public decimal? MinPrice { get; set; }
    public string? Currency { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public string? ImageFileName { get; set; }

    public string LocalName(string culture) =>
        culture.StartsWith("ar", StringComparison.OrdinalIgnoreCase) ? NameAr : NameEn;

    public string LocalBrand(string culture) =>
        culture.StartsWith("ar", StringComparison.OrdinalIgnoreCase) ? BrandNameAr : BrandNameEn;
}
