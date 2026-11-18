using Perfume.Application.Abstractions;
using Perfume.Application.Cart;
using Perfume.Application.Catalog;
using Perfume.Application.Payments;
using Perfume.Domain.Entities;
using Perfume.Domain.Enums;
using Perfume.Domain.Exceptions;
using Perfume.Domain.ValueObjects;

namespace Perfume.Application.Orders;

public sealed class CheckoutService
{
    private readonly ICartStore _cart;
    private readonly IPerfumeQueries _queries;
    private readonly IPerfumeRepository _perfumes;
    private readonly IOrderRepository _orders;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IPaymentGateway _gateway;

    public CheckoutService(
        ICartStore cart,
        IPerfumeQueries queries,
        IPerfumeRepository perfumes,
        IOrderRepository orders,
        IUnitOfWork unitOfWork,
        IPaymentGateway gateway)
    {
        _cart = cart;
        _queries = queries;
        _perfumes = perfumes;
        _orders = orders;
        _unitOfWork = unitOfWork;
        _gateway = gateway;
    }

    public async Task<PlaceOrderResult> PlaceAsync(PlaceOrderCommand command, CancellationToken ct = default)
    {
        if (command.PaymentMethod == PaymentMethod.Online && !_gateway.IsEnabled)
            return PlaceOrderResult.Fail(PlaceOrderError.PaymentUnavailable);

        var items = _cart.Load();
        if (items.Count == 0)
            return PlaceOrderResult.Fail(PlaceOrderError.EmptyCart);

        var ids = items.Select(i => i.VariantId).Distinct().ToList();

        // Names come from the read model (published perfumes only), price and stock from tracked entities.
        var lines = (await _queries.GetCartLinesAsync(ids, ct)).ToDictionary(l => l.VariantId);
        var variants = (await _perfumes.GetVariantsAsync(ids, ct)).ToDictionary(v => v.Id);

        var orderLines = new List<OrderLine>();

        foreach (var item in items)
        {
            if (item.Quantity <= 0 ||
                item.Quantity > CartService.MaxQuantityPerLine ||
                !lines.TryGetValue(item.VariantId, out var line) ||
                !variants.TryGetValue(item.VariantId, out var variant))
            {
                return PlaceOrderResult.Fail(PlaceOrderError.ItemUnavailable);
            }

            if (variant.StockQuantity < item.Quantity)
            {
                return PlaceOrderResult.Fail(
                    PlaceOrderError.InsufficientStock, line.NameAr, line.NameEn);
            }

            orderLines.Add(new OrderLine(
                variant.Id,
                line.NameAr, line.NameEn,
                line.BrandNameAr, line.BrandNameEn,
                variant.SizeMl,
                variant.Price.Amount,   // price is always the current database price
                item.Quantity));
        }

        Order order;
        try
        {
            var address = new ShippingAddress(
                command.FullName, command.Phone, command.Governorate,
                command.City, command.AddressLine, command.Notes);

            var subtotal = orderLines.Sum(l => l.UnitPrice * l.Quantity);
            var shippingFee = ShippingPolicy.Calculate(subtotal);

            order = Order.Place(
                command.UserId, address, command.PaymentMethod, orderLines, shippingFee);

            foreach (var item in items)
                variants[item.VariantId].RemoveStock(item.Quantity);
        }
        catch (DomainException)
        {
            return PlaceOrderResult.Fail(PlaceOrderError.InvalidDetails);
        }

        await _orders.AddAsync(order, ct);

        try
        {
            // One SaveChanges = one transaction: the order and the stock change succeed or fail together.
            await _unitOfWork.SaveChangesAsync(ct);
        }
        catch (ConcurrencyException)
        {
            return PlaceOrderResult.Fail(PlaceOrderError.StockChanged);
        }

        _cart.Save(Array.Empty<CartItem>());
        return PlaceOrderResult.Ok(order.OrderNumber);
    }
}
