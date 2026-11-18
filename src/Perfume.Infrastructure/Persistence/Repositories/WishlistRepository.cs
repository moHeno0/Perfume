using Microsoft.EntityFrameworkCore;
using Perfume.Application.Wishlist;
using Perfume.Domain.Entities;

namespace Perfume.Infrastructure.Persistence.Repositories;

internal sealed class WishlistRepository : IWishlistRepository
{
    private readonly AppDbContext _db;

    public WishlistRepository(AppDbContext db) => _db = db;

    public Task<WishlistItem?> FindAsync(Guid userId, Guid perfumeId, CancellationToken ct = default) =>
        _db.WishlistItems.FirstOrDefaultAsync(w => w.UserId == userId && w.PerfumeId == perfumeId, ct);

    public Task<int> CountAsync(Guid userId, CancellationToken ct = default) =>
        _db.WishlistItems.CountAsync(w => w.UserId == userId, ct);

    public Task<bool> PerfumeIsPublishedAsync(Guid perfumeId, CancellationToken ct = default) =>
        _db.Perfumes.AnyAsync(p => p.Id == perfumeId && p.IsActive, ct);

    public async Task AddAsync(WishlistItem item, CancellationToken ct = default) =>
        await _db.WishlistItems.AddAsync(item, ct);

    public void Remove(WishlistItem item) => _db.WishlistItems.Remove(item);
}
