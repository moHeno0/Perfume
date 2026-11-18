using Perfume.Application.Catalog;
using Perfume.Domain.Enums;

namespace Perfume.Application.Orders;

public interface IOrderQueries
{
    /// <summary>Always filtered by user, so one customer can never read another's order.</summary>
    Task<OrderDetailsDto?> GetByNumberAsync(string orderNumber, Guid userId, CancellationToken ct = default);

    Task<IReadOnlyList<OrderSummaryDto>> GetForUserAsync(Guid userId, CancellationToken ct = default);

    // Admin only: callers must be authorized with the AdminOnly policy.
    Task<OrderDetailsDto?> GetForAdminAsync(string orderNumber, CancellationToken ct = default);

    Task<PagedResult<AdminOrderSummaryDto>> SearchForAdminAsync(
        OrderStatus? status, int page, int pageSize, CancellationToken ct = default);
}
