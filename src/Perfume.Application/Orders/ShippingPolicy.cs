namespace Perfume.Application.Orders;

public static class ShippingPolicy
{
    public const decimal FlatFee = 60m;
    public const decimal FreeShippingThreshold = 3000m;

    public static decimal Calculate(decimal subtotal) =>
        subtotal >= FreeShippingThreshold ? 0m : FlatFee;
}
