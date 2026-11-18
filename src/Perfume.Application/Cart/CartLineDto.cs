namespace Perfume.Application.Cart;

public sealed class CartLineDto
{
    public Guid VariantId { get; set; }
    public string PerfumeSlug { get; set; } = string.Empty;
    public string NameAr { get; set; } = string.Empty;
    public string NameEn { get; set; } = string.Empty;
    public string BrandNameAr { get; set; } = string.Empty;
    public string BrandNameEn { get; set; } = string.Empty;
    public int SizeMl { get; set; }
    public decimal UnitPrice { get; set; }
    public string Currency { get; set; } = "EGP";
    public int StockQuantity { get; set; }
    public string? ImageFileName { get; set; }

    public int Quantity { get; set; }

    public bool IsAvailable => StockQuantity > 0 && Quantity > 0;
    public decimal LineTotal => IsAvailable ? UnitPrice * Quantity : 0m;

    public string LocalName(string culture) =>
        culture.StartsWith("ar", StringComparison.OrdinalIgnoreCase) ? NameAr : NameEn;

    public string LocalBrand(string culture) =>
        culture.StartsWith("ar", StringComparison.OrdinalIgnoreCase) ? BrandNameAr : BrandNameEn;
}
