using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Perfume.Application.Catalog;
using Perfume.Application.Orders;
using Perfume.Domain.Entities;
using Perfume.Domain.Enums;

namespace Perfume.Infrastructure.Persistence.Queries;

internal sealed class OrderQueries : IOrderQueries
{
    private const int MaxPageSize = 50;

    private static readonly Expression<Func<Order, OrderDetailsDto>> ToDetails = o => new OrderDetailsDto
    {
        OrderNumber = o.OrderNumber,
        CreatedAtUtc = o.CreatedAtUtc,
        Status = o.Status,
        PaymentMethod = o.PaymentMethod,
        PaymentStatus = o.PaymentStatus,
        PaidAtUtc = o.PaidAtUtc,
        Currency = o.Currency,
        Subtotal = o.Subtotal,
        ShippingFee = o.ShippingFee,
        Total = o.Total,
        ShipFullName = o.ShippingAddress.FullName,
        ShipPhone = o.ShippingAddress.Phone,
        ShipGovernorate = o.ShippingAddress.Governorate,
        ShipCity = o.ShippingAddress.City,
        ShipAddressLine = o.ShippingAddress.AddressLine,
        ShipNotes = o.ShippingAddress.Notes,
        Items = o.Items
            .OrderBy(i => i.CreatedAtUtc)
            .Select(i => new OrderItemDto
            {
                PerfumeNameAr = i.PerfumeNameAr,
                PerfumeNameEn = i.PerfumeNameEn,
                BrandNameAr = i.BrandNameAr,
                BrandNameEn = i.BrandNameEn,
                SizeMl = i.SizeMl,
                UnitPrice = i.UnitPrice,
                Quantity = i.Quantity,
                LineTotal = i.UnitPrice * i.Quantity
            })
            .ToList()
    };

    private readonly AppDbContext _db;

    public OrderQueries(AppDbContext db) => _db = db;

    public Task<OrderDetailsDto?> GetByNumberAsync(
        string orderNumber, Guid userId, CancellationToken ct = default) =>
        _db.Orders.AsNoTracking()
            .Where(o => o.OrderNumber == orderNumber && o.UserId == userId)
            .Select(ToDetails)
            .FirstOrDefaultAsync(ct);

    public async Task<IReadOnlyList<OrderSummaryDto>> GetForUserAsync(
        Guid userId, CancellationToken ct = default) =>
        await _db.Orders.AsNoTracking()
            .Where(o => o.UserId == userId)
            .OrderByDescending(o => o.CreatedAtUtc)
            .Take(50)
            .Select(o => new OrderSummaryDto
            {
                OrderNumber = o.OrderNumber,
                CreatedAtUtc = o.CreatedAtUtc,
                Status = o.Status,
                Total = o.Total,
                Currency = o.Currency,
                ItemCount = o.Items.Sum(i => i.Quantity),
                PaymentMethod = o.PaymentMethod,
                PaymentStatus = o.PaymentStatus
            })
            .ToListAsync(ct);

    public Task<OrderDetailsDto?> GetForAdminAsync(string orderNumber, CancellationToken ct = default) =>
        _db.Orders.AsNoTracking()
            .Where(o => o.OrderNumber == orderNumber)
            .Select(ToDetails)
            .FirstOrDefaultAsync(ct);

    public async Task<PagedResult<AdminOrderSummaryDto>> SearchForAdminAsync(
        OrderStatus? status, int page, int pageSize, CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, MaxPageSize);

        var query = _db.Orders.AsNoTracking().AsQueryable();

        if (status is { } s)
            query = query.Where(o => o.Status == s);

        var total = await query.CountAsync(ct);

        var items = await query
            .OrderByDescending(o => o.CreatedAtUtc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(o => new AdminOrderSummaryDto
            {
                OrderNumber = o.OrderNumber,
                CreatedAtUtc = o.CreatedAtUtc,
                Status = o.Status,
                Total = o.Total,
                Currency = o.Currency,
                ItemCount = o.Items.Sum(i => i.Quantity),
                CustomerName = o.ShippingAddress.FullName,
                Phone = o.ShippingAddress.Phone,
                Governorate = o.ShippingAddress.Governorate
            })
            .ToListAsync(ct);

        return new PagedResult<AdminOrderSummaryDto>(items, page, pageSize, total);
    }
}
