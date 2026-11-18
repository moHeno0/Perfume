using Perfume.Application.Catalog;

namespace Perfume.Application.Wishlist;

public interface IWishlistQueries
{
    Task<IReadOnlyList<Guid>> GetFavoriteIdsAsync(Guid userId, CancellationToken ct = default);

    /// <summary>Published perfumes the user saved, newest first (same shape as catalog cards).</summary>
    Task<IReadOnlyList<PerfumeListItemDto>> GetItemsAsync(Guid userId, CancellationToken ct = default);
}
