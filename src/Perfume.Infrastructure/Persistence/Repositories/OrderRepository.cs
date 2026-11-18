using Microsoft.EntityFrameworkCore;
using Perfume.Application.Abstractions;
using Perfume.Domain.Entities;
using Perfume.Domain.Enums;

namespace Perfume.Infrastructure.Persistence.Repositories;

internal sealed class OrderRepository : IOrderRepository
{
    private readonly AppDbContext _db;

    public OrderRepository(AppDbContext db) => _db = db;

    public Task AddAsync(Order order, CancellationToken ct = default)
    {
        _db.Orders.Add(order);
        return Task.CompletedTask;
    }

    public Task<Order?> GetByNumberAsync(string orderNumber, CancellationToken ct = default) =>
        _db.Orders.Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.OrderNumber == orderNumber, ct);

    public Task<Order?> GetByNumberForUserAsync(string orderNumber, Guid userId, CancellationToken ct = default) =>
        _db.Orders.Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.OrderNumber == orderNumber && o.UserId == userId, ct);

    public Task<Order?> GetByPaymentProviderOrderIdAsync(string providerOrderId, CancellationToken ct = default) =>
        _db.Orders.Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.PaymentProviderOrderId == providerOrderId, ct);

    public async Task<IReadOnlyList<string>> GetExpiredUnpaidOnlineNumbersAsync(
        DateTime cutoffUtc, int take, CancellationToken ct = default) =>
        await _db.Orders.AsNoTracking()
            .Where(o => o.PaymentMethod == PaymentMethod.Online
                        && o.Status == OrderStatus.Pending
                        && (o.PaymentStatus == PaymentStatus.Pending || o.PaymentStatus == PaymentStatus.Failed)
                        && o.CreatedAtUtc < cutoffUtc)
            .OrderBy(o => o.CreatedAtUtc)
            .Select(o => o.OrderNumber)
            .Take(take)
            .ToListAsync(ct);
}
