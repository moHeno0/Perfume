using System.Globalization;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Perfume.Application.Payments;

namespace Perfume.Web.Features.Payments;

[Route("payments")]
public sealed class PaymentsController : Controller
{
    private readonly PaymentStarter _starter;
    private readonly PaymentService _payments;
    private readonly IPaymentGateway _gateway;
    private readonly ILogger<PaymentsController> _logger;

    public PaymentsController(
        PaymentStarter starter, PaymentService payments, IPaymentGateway gateway, ILogger<PaymentsController> logger)
    {
        _starter = starter;
        _payments = payments;
        _gateway = gateway;
        _logger = logger;
    }

    private static bool IsArabic => CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ar";
    private string RemoteIp => HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";

    // ------------------------------------------------------------ "Pay now" for an existing order

    [HttpPost("start/{orderNumber}")]
    [Authorize]
    [EnableRateLimiting("checkout")]
    public async Task<IActionResult> Start(string orderNumber, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(orderNumber) || orderNumber.Length > 32)
            return NotFound();

        var number = orderNumber.Trim().ToUpperInvariant();
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        var result = await _starter.StartAsync(number, userId, User.Identity?.Name ?? string.Empty, ct);

        if (result.Success)
            return Redirect(result.RedirectUrl!);

        _logger.LogWarning("Could not start a payment for order {OrderNumber}: {Outcome}", number, result.Outcome);

        TempData["PaymentError"] = result.Outcome switch
        {
            StartPaymentOutcome.NotPayable => IsArabic
                ? "الطلب ده مبقاش متاح للدفع (انتهت المهلة أو اتدفع بالفعل)."
                : "This order can no longer be paid (it expired or is already paid).",
            StartPaymentOutcome.Disabled => IsArabic ? "الدفع الأونلاين غير متاح حاليًا." : "Online payment is not available right now.",
            _ => IsArabic ? "تعذّر بدء الدفع. حاول تاني بعد شوية." : "We couldn't start the payment. Please try again shortly."
        };

        return RedirectToAction("Details", "Orders", new { orderNumber = number });
    }

    // ------------------------------------------------------------ the customer comes back from Paymob

    [HttpGet("paymob/return")]
    [AllowAnonymous]
    public async Task<IActionResult> PaymobReturn(CancellationToken ct)
    {
        var query = Request.Query.ToDictionary(pair => pair.Key, pair => pair.Value.ToString());
        var parsed = _gateway.ParseRedirect(query);

        // The query string can be typed by anyone: only a valid signature is believed.
        if (parsed.Status != CallbackParseStatus.Valid || parsed.Callback is null)
        {
            _logger.LogWarning("Payment return rejected (bad signature) from {RemoteIp}", RemoteIp);
            TempData["PaymentError"] = IsArabic
                ? "تعذّر التحقق من نتيجة الدفع. لو اتخصم منك مبلغ هيظهر في طلبك قريبًا."
                : "We couldn't verify the payment result. If you were charged, it will show on your order shortly.";
            return RedirectToAction("Index", "Orders");
        }

        var outcome = await _payments.ApplyCallbackAsync(parsed.Callback, ct);
        LogOutcome(outcome, "return");
        SetCustomerMessage(outcome);

        return outcome.OrderNumber is null
            ? RedirectToAction("Index", "Orders")
            : RedirectToAction("Details", "Orders", new { orderNumber = outcome.OrderNumber });
    }

    // ------------------------------------------------------------ Paymob -> our server

    [HttpPost("paymob/webhook")]
    [AllowAnonymous]
    [IgnoreAntiforgeryToken]
    [EnableRateLimiting("webhook")]
    public async Task<IActionResult> PaymobWebhook(CancellationToken ct)
    {
        string body;
        using (var reader = new StreamReader(Request.Body, Encoding.UTF8))
            body = await reader.ReadToEndAsync(ct);

        var parsed = _gateway.ParseWebhook(body, Request.Query["hmac"].ToString());

        if (parsed.Status == CallbackParseStatus.Invalid)
        {
            _logger.LogWarning("Payment webhook rejected (bad signature) from {RemoteIp}", RemoteIp);
            return Unauthorized();
        }

        if (parsed.Status == CallbackParseStatus.Ignored || parsed.Callback is null)
            return Ok();

        var outcome = await _payments.ApplyCallbackAsync(parsed.Callback, ct);
        LogOutcome(outcome, "webhook");

        // 409 lets the provider retry if we lost a race with another update.
        return outcome.Outcome == PaymentOutcome.Conflict ? StatusCode(StatusCodes.Status409Conflict) : Ok();
    }

    // ------------------------------------------------------------ helpers

    private void LogOutcome(ApplyPaymentResult outcome, string source)
    {
        var level = outcome.Outcome switch
        {
            PaymentOutcome.AmountMismatch or PaymentOutcome.DuplicatePayment or PaymentOutcome.PaidAfterCancellation or PaymentOutcome.NotFound
                => LogLevel.Warning,
            _ => LogLevel.Information
        };

        _logger.Log(level, "Payment {Source}: order {OrderNumber} -> {Outcome}", source, outcome.OrderNumber, outcome.Outcome);
    }

    private void SetCustomerMessage(ApplyPaymentResult outcome)
    {
        var ar = IsArabic;

        switch (outcome.Outcome)
        {
            case PaymentOutcome.Applied:
            case PaymentOutcome.AlreadyApplied:
                TempData["PaymentSuccess"] = ar
                    ? "تم استلام الدفع بنجاح. شكرًا ليك!"
                    : "Payment received. Thank you!";
                break;

            case PaymentOutcome.Pending:
                TempData["PaymentInfo"] = ar
                    ? "الدفع قيد المعالجة. هنحدّث حالة الطلب أول ما يتأكد."
                    : "Your payment is being processed. The order will update as soon as it is confirmed.";
                break;

            case PaymentOutcome.Failed:
                TempData["PaymentError"] = ar
                    ? "عملية الدفع ما اكتملتش. تقدر تحاول تاني من صفحة الطلب."
                    : "The payment didn't go through. You can try again from the order page.";
                break;

            default:
                TempData["PaymentError"] = ar
                    ? "تعذّر تأكيد الدفع. لو اتخصم منك مبلغ، هنتواصل معاك."
                    : "We couldn't confirm the payment. If you were charged, we will contact you.";
                break;
        }
    }
}
