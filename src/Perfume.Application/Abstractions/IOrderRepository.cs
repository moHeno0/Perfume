using Perfume.Domain.Entities;

namespace Perfume.Application.Abstractions;

public interface IOrderRepository
{
    Task AddAsync(Order order, CancellationToken ct = default);

    /// <summary>Tracked order with its items (used when the order will be modified).</summary>
    Task<Order?> GetByNumberAsync(string orderNumber, CancellationToken ct = default);

    /// <summary>Tracked, and only if the order belongs to this user.</summary>
    Task<Order?> GetByNumberForUserAsync(string orderNumber, Guid userId, CancellationToken ct = default);

    Task<Order?> GetByPaymentProviderOrderIdAsync(string providerOrderId, CancellationToken ct = default);

    /// <summary>Order numbers of online orders still unpaid after the cutoff.</summary>
    Task<IReadOnlyList<string>> GetExpiredUnpaidOnlineNumbersAsync(DateTime cutoffUtc, int take, CancellationToken ct = default);
}
