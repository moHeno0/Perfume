namespace Perfume.Application.Orders;

public enum PlaceOrderError
{
    None = 0,
    EmptyCart,
    ItemUnavailable,
    InsufficientStock,
    StockChanged,
    InvalidDetails,
    PaymentUnavailable
}

public sealed class PlaceOrderResult
{
    public bool Success { get; private init; }
    public string? OrderNumber { get; private init; }
    public PlaceOrderError Error { get; private init; }
    public string? ItemNameAr { get; private init; }
    public string? ItemNameEn { get; private init; }

    public static PlaceOrderResult Ok(string orderNumber) =>
        new() { Success = true, OrderNumber = orderNumber };

    public static PlaceOrderResult Fail(
        PlaceOrderError error, string? itemNameAr = null, string? itemNameEn = null) =>
        new() { Error = error, ItemNameAr = itemNameAr, ItemNameEn = itemNameEn };
}
