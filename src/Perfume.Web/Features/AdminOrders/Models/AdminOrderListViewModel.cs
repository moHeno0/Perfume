using Perfume.Application.Catalog;
using Perfume.Application.Orders;
using Perfume.Domain.Enums;

namespace Perfume.Web.Features.AdminOrders.Models;

public sealed record AdminOrderListViewModel(
    PagedResult<AdminOrderSummaryDto> Result,
    OrderStatus? Status);
