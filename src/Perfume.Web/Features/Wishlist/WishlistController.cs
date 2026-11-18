using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Perfume.Application.Wishlist;

namespace Perfume.Web.Features.Wishlist;

[Route("wishlist")]
[Authorize]
public sealed class WishlistController : Controller
{
    private readonly IWishlistQueries _queries;
    private readonly WishlistService _service;

    public WishlistController(IWishlistQueries queries, WishlistService service)
    {
        _queries = queries;
        _service = service;
    }

    private Guid CurrentUserId() => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpGet("")]
    public async Task<IActionResult> Index(CancellationToken ct) =>
        View(await _queries.GetItemsAsync(CurrentUserId(), ct));

    [HttpPost("toggle")]
    [EnableRateLimiting("wishlist")]
    public async Task<IActionResult> Toggle(
        [FromForm] Guid perfumeId, [FromForm] string? returnUrl, CancellationToken ct)
    {
        var result = await _service.ToggleAsync(CurrentUserId(), perfumeId, ct);

        // The heart button calls this with fetch() for an instant update; without JS it is a normal form post.
        if (Request.Headers["X-Requested-With"] == "fetch")
        {
            if (result.Outcome is WishlistOutcome.NotFound or WishlistOutcome.LimitReached)
                return BadRequest();

            return Json(new { favorite = result.IsFavorite, count = result.Count });
        }

        return !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)
            ? LocalRedirect(returnUrl)
            : RedirectToAction(nameof(Index));
    }
}
