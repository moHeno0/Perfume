using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Perfume.Application.Orders;

namespace Perfume.Web.Features.Orders;

[Route("orders")]
[Authorize]
public sealed class OrdersController : Controller
{
    private readonly IOrderQueries _orders;

    public OrdersController(IOrderQueries orders) => _orders = orders;

    [HttpGet("")]
    public async Task<IActionResult> Index(CancellationToken ct) =>
        View(await _orders.GetForUserAsync(CurrentUserId(), ct));

    [HttpGet("{orderNumber}")]
    public async Task<IActionResult> Details(string orderNumber, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(orderNumber) || orderNumber.Length > 32)
            return NotFound();

        // The query filters by the signed-in user: other people's orders look like "not found".
        var order = await _orders.GetByNumberAsync(orderNumber.Trim().ToUpperInvariant(), CurrentUserId(), ct);
        return order is null ? NotFound() : View(order);
    }

    private Guid CurrentUserId() =>
        Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
}
