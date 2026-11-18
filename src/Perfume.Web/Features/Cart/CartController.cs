using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Perfume.Application.Cart;

namespace Perfume.Web.Features.Cart;

[Route("cart")]
[AllowAnonymous]
public sealed class CartController : Controller
{
    private readonly CartService _cart;

    public CartController(CartService cart) => _cart = cart;

    [HttpGet("")]
    public async Task<IActionResult> Index(CancellationToken ct) =>
        View(await _cart.GetAsync(ct));

    [HttpPost("add")]
    public async Task<IActionResult> Add(
        [FromForm] Guid variantId, [FromForm] int quantity = 1, CancellationToken ct = default)
    {
        var result = await _cart.AddAsync(variantId, quantity, ct);
        SetMessage(result);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("update")]
    public async Task<IActionResult> Update(
        [FromForm] Guid variantId, [FromForm] int quantity, CancellationToken ct = default)
    {
        var result = await _cart.SetQuantityAsync(variantId, quantity, ct);
        SetMessage(result);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("remove")]
    public IActionResult Remove([FromForm] Guid variantId)
    {
        _cart.Remove(variantId);
        return RedirectToAction(nameof(Index));
    }

    private void SetMessage(CartResult result)
    {
        var ar = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ar";

        TempData["CartMessage"] = result switch
        {
            CartResult.QuantityAdjusted => ar
                ? "تم تعديل الكمية حسب المتاح بالمخزون."
                : "Quantity was adjusted to the available stock.",
            CartResult.OutOfStock => ar ? "هذا الحجم غير متوفر حاليًا." : "This size is out of stock.",
            CartResult.NotFound => ar ? "المنتج غير موجود." : "Product not found.",
            CartResult.CartFull => ar ? "السلة وصلت للحد الأقصى." : "Your cart is full.",
            _ => null
        };
    }
}
