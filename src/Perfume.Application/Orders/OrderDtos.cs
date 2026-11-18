using Perfume.Domain.Enums;

namespace Perfume.Application.Orders;

public sealed class OrderSummaryDto
{
    public string OrderNumber { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; }
    public OrderStatus Status { get; set; }
    public decimal Total { get; set; }
    public string Currency { get; set; } = "EGP";
    public int ItemCount { get; set; }
    public PaymentMethod PaymentMethod { get; set; }
    public PaymentStatus PaymentStatus { get; set; }
}

public sealed class OrderItemDto
{
    public string PerfumeNameAr { get; set; } = string.Empty;
    public string PerfumeNameEn { get; set; } = string.Empty;
    public string BrandNameAr { get; set; } = string.Empty;
    public string BrandNameEn { get; set; } = string.Empty;
    public int SizeMl { get; set; }
    public decimal UnitPrice { get; set; }
    public int Quantity { get; set; }
    public decimal LineTotal { get; set; }

    public string LocalName(string culture) =>
        culture.StartsWith("ar", StringComparison.OrdinalIgnoreCase) ? PerfumeNameAr : PerfumeNameEn;

    public string LocalBrand(string culture) =>
        culture.StartsWith("ar", StringComparison.OrdinalIgnoreCase) ? BrandNameAr : BrandNameEn;
}

public sealed class OrderDetailsDto
{
    public string OrderNumber { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; }
    public OrderStatus Status { get; set; }
    public PaymentMethod PaymentMethod { get; set; }
    public PaymentStatus PaymentStatus { get; set; }
    public DateTime? PaidAtUtc { get; set; }
    public string Currency { get; set; } = "EGP";
    public decimal Subtotal { get; set; }
    public decimal ShippingFee { get; set; }
    public decimal Total { get; set; }

    public string ShipFullName { get; set; } = string.Empty;
    public string ShipPhone { get; set; } = string.Empty;
    public string ShipGovernorate { get; set; } = string.Empty;
    public string ShipCity { get; set; } = string.Empty;
    public string ShipAddressLine { get; set; } = string.Empty;
    public string? ShipNotes { get; set; }

    public List<OrderItemDto> Items { get; set; } = new();
}
