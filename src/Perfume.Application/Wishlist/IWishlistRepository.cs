using Perfume.Domain.Entities;

namespace Perfume.Application.Wishlist;

public interface IWishlistRepository
{
    Task<WishlistItem?> FindAsync(Guid userId, Guid perfumeId, CancellationToken ct = default);
    Task<int> CountAsync(Guid userId, CancellationToken ct = default);
    Task<bool> PerfumeIsPublishedAsync(Guid perfumeId, CancellationToken ct = default);
    Task AddAsync(WishlistItem item, CancellationToken ct = default);
    void Remove(WishlistItem item);
}
