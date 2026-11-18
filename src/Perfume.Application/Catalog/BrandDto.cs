namespace Perfume.Application.Catalog;

public sealed class BrandDto
{
    public string Slug { get; set; } = string.Empty;
    public string NameAr { get; set; } = string.Empty;
    public string NameEn { get; set; } = string.Empty;

    public string LocalName(string culture) =>
        culture.StartsWith("ar", StringComparison.OrdinalIgnoreCase) ? NameAr : NameEn;
}
