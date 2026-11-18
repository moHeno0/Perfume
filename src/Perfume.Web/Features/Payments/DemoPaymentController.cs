using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Perfume.Application.Orders;
using Perfume.Application.Payments;
using Perfume.Domain.Enums;

namespace Perfume.Web.Features.Payments;

/// <summary>A stand-in checkout page for local development (Paymob:Mode = Demo). Hidden everywhere else.</summary>
[Route("payments/demo")]
[Authorize]
public sealed class DemoPaymentController : Controller
{
    private readonly IOrderQueries _orders;
    private readonly PaymentService _payments;
    private readonly IWebHostEnvironment _environment;

    public DemoPaymentController(IOrderQueries orders, PaymentService payments, IWebHostEnvironment environment)
    {
        _orders = orders;
        _payments = payments;
        _environment = environment;
    }

    private Guid CurrentUserId() => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpGet("{orderNumber}")]
    public async Task<IActionResult> Index(string orderNumber, CancellationToken ct)
    {
        if (!_environment.IsDevelopment()) return NotFound();

        var order = await _orders.GetByNumberAsync(orderNumber.Trim().ToUpperInvariant(), CurrentUserId(), ct);
        return order is null ? NotFound() : View("DemoPayment", order);
    }

    [HttpPost("{orderNumber}/complete")]
    public async Task<IActionResult> Complete(string orderNumber, [FromForm] string outcome, CancellationToken ct)
    {
        if (!_environment.IsDevelopment()) return NotFound();

        var number = orderNumber.Trim().ToUpperInvariant();
        var order = await _orders.GetByNumberAsync(number, CurrentUserId(), ct);
        if (order is null || order.PaymentMethod != PaymentMethod.Online) return NotFound();

        var success = outcome == "success";

        var result = await _payments.ApplyCallbackAsync(new PaymentCallbackResult(
            ProviderOrderId: "DEMO-" + number,
            MerchantReference: number,
            TransactionId: "DEMO-TXN-" + Guid.NewGuid().ToString("N")[..12],
            AmountCents: PaymentService.ToCents(order.Total),
            Currency: order.Currency,
            Success: success,
            Pending: false,
            Voided: false,
            Refunded: false), ct);

        if (success && result.Outcome is PaymentOutcome.Applied or PaymentOutcome.AlreadyApplied)
            TempData["PaymentSuccess"] = "Payment received (demo mode).";
        else
            TempData["PaymentError"] = "The demo payment failed. You can try again from the order page.";

        return RedirectToAction("Details", "Orders", new { orderNumber = number });
    }
}
