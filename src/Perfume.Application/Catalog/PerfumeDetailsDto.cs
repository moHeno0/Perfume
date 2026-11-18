using Perfume.Domain.Enums;

namespace Perfume.Application.Catalog;

public sealed class PerfumeDetailsDto
{
    public Guid Id { get; set; }
    public string Slug { get; set; } = string.Empty;
    public string NameAr { get; set; } = string.Empty;
    public string NameEn { get; set; } = string.Empty;
    public string DescriptionAr { get; set; } = string.Empty;
    public string DescriptionEn { get; set; } = string.Empty;
    public string BrandSlug { get; set; } = string.Empty;
    public string BrandNameAr { get; set; } = string.Empty;
    public string BrandNameEn { get; set; } = string.Empty;
    public Gender Gender { get; set; }
    public Concentration Concentration { get; set; }
    public bool Spin360 { get; set; }
    public List<string> Images { get; set; } = new();
    public List<VariantDto> Variants { get; set; } = new();

    public string LocalName(string culture) =>
        culture.StartsWith("ar", StringComparison.OrdinalIgnoreCase) ? NameAr : NameEn;

    public string LocalDescription(string culture) =>
        culture.StartsWith("ar", StringComparison.OrdinalIgnoreCase) ? DescriptionAr : DescriptionEn;

    public string LocalBrand(string culture) =>
        culture.StartsWith("ar", StringComparison.OrdinalIgnoreCase) ? BrandNameAr : BrandNameEn;
}

public sealed class VariantDto
{
    public Guid Id { get; set; }
    public int SizeMl { get; set; }
    public decimal Price { get; set; }
    public string Currency { get; set; } = "EGP";
    public bool InStock { get; set; }
}
