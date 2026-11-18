using Perfume.Application.Abstractions;
using Perfume.Domain.Enums;
using Perfume.Domain.Exceptions;

namespace Perfume.Application.Orders;

public enum OrderUpdateResult
{
    Ok,
    NotFound,
    InvalidTransition,
    Conflict
}

public sealed class OrderManagementService
{
    private readonly IOrderRepository _orders;
    private readonly IPerfumeRepository _perfumes;
    private readonly IUnitOfWork _unitOfWork;

    public OrderManagementService(
        IOrderRepository orders, IPerfumeRepository perfumes, IUnitOfWork unitOfWork)
    {
        _orders = orders;
        _perfumes = perfumes;
        _unitOfWork = unitOfWork;
    }

    public async Task<OrderUpdateResult> ChangeStatusAsync(
        string orderNumber, OrderStatus target, CancellationToken ct = default)
    {
        var order = await _orders.GetByNumberAsync(orderNumber, ct);
        if (order is null)
            return OrderUpdateResult.NotFound;

        try
        {
            switch (target)
            {
                case OrderStatus.Confirmed:
                    order.Confirm();
                    break;

                case OrderStatus.Shipped:
                    order.Ship();
                    break;

                case OrderStatus.Delivered:
                    order.Deliver();
                    break;

                case OrderStatus.Cancelled:
                    order.Cancel();
                    await RestoreStockAsync(order.Items.ToList(), ct);
                    break;

                default:
                    return OrderUpdateResult.InvalidTransition;
            }
        }
        catch (DomainException)
        {
            return OrderUpdateResult.InvalidTransition;
        }

        try
        {
            // Status change and stock restore are saved in one transaction.
            await _unitOfWork.SaveChangesAsync(ct);
        }
        catch (ConcurrencyException)
        {
            return OrderUpdateResult.Conflict;
        }

        return OrderUpdateResult.Ok;
    }

    /// <summary>
    /// Cancels an online order whose payment window ran out and returns its stock.
    /// Returns false when it is no longer eligible (e.g. it was paid in the meantime).
    /// </summary>
    public async Task<bool> CancelIfPaymentExpiredAsync(
        string orderNumber, DateTime cutoffUtc, CancellationToken ct = default)
    {
        var order = await _orders.GetByNumberAsync(orderNumber, ct);
        if (order is null || !order.IsPaymentExpired(cutoffUtc))
            return false;

        try
        {
            order.Cancel();
            await RestoreStockAsync(order.Items.ToList(), ct);
            await _unitOfWork.SaveChangesAsync(ct);
            return true;
        }
        catch (ConcurrencyException)
        {
            return false;   // paid at the same moment; the next run sees the new state
        }
        catch (DomainException)
        {
            return false;
        }
    }

    private async Task RestoreStockAsync(
        IReadOnlyCollection<Perfume.Domain.Entities.OrderItem> items, CancellationToken ct)
    {
        var ids = items.Select(i => i.VariantId).Distinct().ToList();
        var variants = (await _perfumes.GetVariantsAsync(ids, ct)).ToDictionary(v => v.Id);

        foreach (var item in items)
        {
            // The variant may have been deleted since the order was placed.
            if (variants.TryGetValue(item.VariantId, out var variant))
                variant.AddStock(item.Quantity);
        }
    }
}
