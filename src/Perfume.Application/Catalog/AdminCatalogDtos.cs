using Perfume.Domain.Enums;

namespace Perfume.Application.Catalog;

public sealed class AdminProductListItemDto
{
    public Guid Id { get; set; }
    public string Slug { get; set; } = string.Empty;
    public string NameAr { get; set; } = string.Empty;
    public string NameEn { get; set; } = string.Empty;
    public string BrandNameAr { get; set; } = string.Empty;
    public string BrandNameEn { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public int VariantCount { get; set; }
    public int TotalStock { get; set; }
    public decimal? MinPrice { get; set; }
    public string? Currency { get; set; }

    public string LocalName(string culture) =>
        culture.StartsWith("ar", StringComparison.OrdinalIgnoreCase) ? NameAr : NameEn;

    public string LocalBrand(string culture) =>
        culture.StartsWith("ar", StringComparison.OrdinalIgnoreCase) ? BrandNameAr : BrandNameEn;
}

public sealed class AdminVariantDto
{
    public Guid Id { get; set; }
    public int SizeMl { get; set; }
    public decimal Price { get; set; }
    public string Currency { get; set; } = "EGP";
    public int StockQuantity { get; set; }
}

public sealed class AdminProductDto
{
    public Guid Id { get; set; }
    public string Slug { get; set; } = string.Empty;
    public string NameAr { get; set; } = string.Empty;
    public string NameEn { get; set; } = string.Empty;
    public string DescriptionAr { get; set; } = string.Empty;
    public string DescriptionEn { get; set; } = string.Empty;
    public Guid BrandId { get; set; }
    public Gender Gender { get; set; }
    public Concentration Concentration { get; set; }
    public bool IsActive { get; set; }
    public bool Spin360 { get; set; }
    public List<AdminImageDto> Images { get; set; } = new();
    public List<AdminVariantDto> Variants { get; set; } = new();
}

public sealed class AdminBrandDto
{
    public Guid Id { get; set; }
    public string Slug { get; set; } = string.Empty;
    public string NameAr { get; set; } = string.Empty;
    public string NameEn { get; set; } = string.Empty;
    public int ProductCount { get; set; }
}

public sealed class AdminImageDto
{
    public Guid Id { get; set; }
    public string FileName { get; set; } = string.Empty;
}
