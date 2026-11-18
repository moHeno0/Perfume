using Perfume.Domain.Common;
using Perfume.Domain.ValueObjects;

namespace Perfume.Domain.Entities;

public sealed class OrderItem : Entity
{
    public Guid OrderId { get; private set; }
    public Guid VariantId { get; private set; }
    public string PerfumeNameAr { get; private set; }
    public string PerfumeNameEn { get; private set; }
    public string BrandNameAr { get; private set; }
    public string BrandNameEn { get; private set; }
    public int SizeMl { get; private set; }
    public decimal UnitPrice { get; private set; }
    public int Quantity { get; private set; }

    public decimal LineTotal => UnitPrice * Quantity;

    private OrderItem()
    {
        PerfumeNameAr = string.Empty;
        PerfumeNameEn = string.Empty;
        BrandNameAr = string.Empty;
        BrandNameEn = string.Empty;
    }

    internal OrderItem(Guid orderId, OrderLine line)
    {
        OrderId = orderId;
        VariantId = line.VariantId;
        PerfumeNameAr = Guard.NotEmpty(line.PerfumeNameAr, "Perfume name (ar)", 200);
        PerfumeNameEn = Guard.NotEmpty(line.PerfumeNameEn, "Perfume name (en)", 200);
        BrandNameAr = Guard.NotEmpty(line.BrandNameAr, "Brand name (ar)", 200);
        BrandNameEn = Guard.NotEmpty(line.BrandNameEn, "Brand name (en)", 200);
        SizeMl = Guard.Positive(line.SizeMl, "Size");
        UnitPrice = Guard.Positive(line.UnitPrice, "Unit price");
        Quantity = Guard.Positive(line.Quantity, "Quantity");
    }
}
