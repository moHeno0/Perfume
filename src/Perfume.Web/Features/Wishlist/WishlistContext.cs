using System.Security.Claims;
using Perfume.Application.Wishlist;

namespace Perfume.Web.Features.Wishlist;

/// <summary>
/// Request-scoped cache of the signed-in user's favourite ids. One query per request
/// no matter how many cards or hearts the page renders; anonymous visitors cost nothing.
/// </summary>
public sealed class WishlistContext
{
    private readonly IHttpContextAccessor _http;
    private readonly IWishlistQueries _queries;
    private HashSet<Guid>? _ids;

    public WishlistContext(IHttpContextAccessor http, IWishlistQueries queries)
    {
        _http = http;
        _queries = queries;
    }

    private async ValueTask<HashSet<Guid>> LoadAsync()
    {
        if (_ids is not null)
            return _ids;

        var context = _http.HttpContext;
        var raw = context?.User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (context is null || context.User.Identity?.IsAuthenticated != true || !Guid.TryParse(raw, out var userId))
        {
            _ids = new HashSet<Guid>();
            return _ids;
        }

        var ids = await _queries.GetFavoriteIdsAsync(userId, context.RequestAborted);
        _ids = ids.ToHashSet();
        return _ids;
    }

    public async Task<bool> ContainsAsync(Guid perfumeId) => (await LoadAsync()).Contains(perfumeId);

    public async Task<int> CountAsync() => (await LoadAsync()).Count;
}
