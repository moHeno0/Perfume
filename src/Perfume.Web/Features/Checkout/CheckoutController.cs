using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Perfume.Application.Cart;
using Perfume.Application.Orders;
using Perfume.Domain.Enums;
using Perfume.Infrastructure.Identity;
using Perfume.Web.Features.Checkout.Models;
using Perfume.Web.Features.Payments;

namespace Perfume.Web.Features.Checkout;

[Route("checkout")]
[Authorize]
public sealed class CheckoutController : Controller
{
    private readonly CartService _cart;
    private readonly CheckoutService _checkout;
    private readonly UserManager<AppUser> _users;
    private readonly PaymentStarter _payments;
    private readonly ILogger<CheckoutController> _logger;

    public CheckoutController(
        CartService cart,
        CheckoutService checkout,
        UserManager<AppUser> users,
        PaymentStarter payments,
        ILogger<CheckoutController> logger)
    {
        _cart = cart;
        _checkout = checkout;
        _users = users;
        _payments = payments;
        _logger = logger;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var cart = await _cart.GetAsync(ct);
        if (cart.ItemCount == 0)
            return RedirectToAction("Index", "Cart");

        var user = await _users.GetUserAsync(User);
        var form = new CheckoutForm { FullName = user?.FullName ?? string.Empty };

        return View(new CheckoutViewModel(form, cart));
    }

    [HttpPost("")]
    [EnableRateLimiting("checkout")]
    public async Task<IActionResult> Index([Bind(Prefix = "Form")] CheckoutForm form, CancellationToken ct)
    {
        var ar = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ar";

        if (!Governorates.IsValid(form.Governorate))
            ModelState.AddModelError("Form.Governorate", ar ? "اختر المحافظة." : "Select a governorate.");

        if (form.PaymentMethod is not ("cod" or "online"))
            ModelState.AddModelError("Form.PaymentMethod", ar ? "اختر طريقة الدفع." : "Select a payment method.");

        if (ModelState.IsValid)
        {
            var method = form.PaymentMethod == "online" ? PaymentMethod.Online : PaymentMethod.CashOnDelivery;
            var userId = Guid.Parse(_users.GetUserId(User)!);

            var result = await _checkout.PlaceAsync(new PlaceOrderCommand(
                userId, form.FullName, form.Phone, form.Governorate,
                form.City, form.AddressLine, form.Notes, method), ct);

            if (result.Success)
            {
                if (method == PaymentMethod.Online)
                {
                    var start = await _payments.StartAsync(result.OrderNumber!, userId, User.Identity?.Name ?? string.Empty, ct);

                    if (start.Success)
                        return Redirect(start.RedirectUrl!);

                    // The order exists (stock is held): the customer can retry from the order page.
                    _logger.LogWarning("Could not start the online payment for order {OrderNumber}: {Outcome}",
                        result.OrderNumber, start.Outcome);

                    TempData["PaymentError"] = ar
                        ? "تم تسجيل طلبك لكن تعذّر بدء الدفع. اضغط \"ادفع الآن\" للمحاولة تاني."
                        : "Your order was saved but the payment could not be started. Press \"Pay now\" to try again.";
                }

                TempData["OrderPlaced"] = true;
                return RedirectToAction("Details", "Orders", new { orderNumber = result.OrderNumber });
            }

            ModelState.AddModelError(string.Empty, Describe(result, ar));
        }

        var cart = await _cart.GetAsync(ct);
        if (cart.ItemCount == 0)
            return RedirectToAction("Index", "Cart");

        return View(new CheckoutViewModel(form, cart));
    }

    private static string Describe(PlaceOrderResult result, bool ar) => result.Error switch
    {
        PlaceOrderError.EmptyCart => ar ? "سلتك فارغة." : "Your cart is empty.",
        PlaceOrderError.InsufficientStock => ar
            ? $"الكمية المطلوبة من «{result.ItemNameAr}» غير متوفرة. عدّل السلة وحاول مرة أخرى."
            : $"Not enough stock for \"{result.ItemNameEn}\". Please update your cart.",
        PlaceOrderError.StockChanged => ar
            ? "تغير المخزون أثناء إتمام الطلب. حاول مرة أخرى."
            : "Stock changed while placing your order. Please try again.",
        PlaceOrderError.InvalidDetails => ar
            ? "بيانات الشحن غير صحيحة."
            : "Some shipping details are invalid.",
        PlaceOrderError.PaymentUnavailable => ar
            ? "الدفع الأونلاين غير متاح حاليًا. اختار الدفع عند الاستلام."
            : "Online payment isn't available right now. Please choose cash on delivery.",
        _ => ar
            ? "بعض المنتجات لم تعد متاحة. راجع السلة."
            : "Some items are no longer available. Please review your cart."
    };
}
