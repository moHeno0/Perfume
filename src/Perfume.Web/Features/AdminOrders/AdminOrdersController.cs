using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Perfume.Application.Orders;
using Perfume.Domain.Enums;
using Perfume.Web.Features.AdminOrders.Models;

namespace Perfume.Web.Features.AdminOrders;

[Route("admin/orders")]
[Authorize(Policy = "AdminOnly")]
public sealed class AdminOrdersController : Controller
{
    private const int PageSize = 20;

    private readonly IOrderQueries _queries;
    private readonly OrderManagementService _service;
    private readonly ILogger<AdminOrdersController> _logger;

    public AdminOrdersController(
        IOrderQueries queries, OrderManagementService service, ILogger<AdminOrdersController> logger)
    {
        _queries = queries;
        _service = service;
        _logger = logger;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index(
        [FromQuery] OrderStatus? status, [FromQuery] int page = 1, CancellationToken ct = default)
    {
        if (status is { } s && !Enum.IsDefined(s))
            status = null;

        var result = await _queries.SearchForAdminAsync(status, page, PageSize, ct);
        return View(new AdminOrderListViewModel(result, status));
    }

    [HttpGet("{orderNumber}")]
    public async Task<IActionResult> Details(string orderNumber, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(orderNumber) || orderNumber.Length > 32)
            return NotFound();

        var order = await _queries.GetForAdminAsync(orderNumber.Trim().ToUpperInvariant(), ct);
        return order is null ? NotFound() : View(order);
    }

    [HttpPost("{orderNumber}/status")]
    public async Task<IActionResult> UpdateStatus(
        string orderNumber, [FromForm] OrderStatus status, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(orderNumber) || orderNumber.Length > 32)
            return NotFound();

        var result = await _service.ChangeStatusAsync(orderNumber.Trim().ToUpperInvariant(), status, ct);

        // Audit trail for sensitive admin actions (only validated values are logged).
        var adminId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (result == OrderUpdateResult.Ok)
            _logger.LogInformation("Admin {AdminId} set order {OrderNumber} to {Status}",
                adminId, orderNumber.Trim().ToUpperInvariant(), status);
        else
            _logger.LogWarning("Admin {AdminId} failed to set an order to {Status}: {Result}", adminId, status, result);

        var ar = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ar";
        TempData["AdminMessage"] = result switch
        {
            OrderUpdateResult.Ok => ar ? "تم تحديث حالة الطلب." : "Order status updated.",
            OrderUpdateResult.NotFound => ar ? "الطلب غير موجود." : "Order not found.",
            OrderUpdateResult.InvalidTransition => ar
                ? "لا يمكن تنفيذ هذا الإجراء على حالة الطلب الحالية."
                : "That action isn't allowed for the order's current status.",
            _ => ar
                ? "تم تعديل الطلب من مستخدم آخر. حدّث الصفحة وحاول مرة أخرى."
                : "The order was changed by someone else. Refresh and try again."
        };

        return RedirectToAction(nameof(Details), new { orderNumber });
    }
}
