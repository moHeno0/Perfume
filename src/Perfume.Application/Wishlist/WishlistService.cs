using Perfume.Application.Abstractions;
using Perfume.Domain.Entities;

namespace Perfume.Application.Wishlist;

public enum WishlistOutcome
{
    Added,
    Removed,
    NotFound,
    LimitReached
}

public sealed record WishlistToggleResult(WishlistOutcome Outcome, int Count)
{
    public bool IsFavorite => Outcome == WishlistOutcome.Added;
}

public sealed class WishlistService
{
    public const int MaxItems = 200;

    private readonly IWishlistRepository _repository;
    private readonly IUnitOfWork _unitOfWork;

    public WishlistService(IWishlistRepository repository, IUnitOfWork unitOfWork)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
    }

    public async Task<WishlistToggleResult> ToggleAsync(Guid userId, Guid perfumeId, CancellationToken ct = default)
    {
        var existing = await _repository.FindAsync(userId, perfumeId, ct);

        if (existing is not null)
        {
            _repository.Remove(existing);
            await _unitOfWork.SaveChangesAsync(ct);
            return new WishlistToggleResult(WishlistOutcome.Removed, await _repository.CountAsync(userId, ct));
        }

        if (!await _repository.PerfumeIsPublishedAsync(perfumeId, ct))
            return new WishlistToggleResult(WishlistOutcome.NotFound, await _repository.CountAsync(userId, ct));

        var current = await _repository.CountAsync(userId, ct);
        if (current >= MaxItems)
            return new WishlistToggleResult(WishlistOutcome.LimitReached, current);

        await _repository.AddAsync(WishlistItem.Create(userId, perfumeId), ct);

        try
        {
            await _unitOfWork.SaveChangesAsync(ct);
        }
        catch (ConcurrencyException)
        {
            // A parallel request already saved it (unique index): the end state is the same.
        }

        return new WishlistToggleResult(WishlistOutcome.Added, await _repository.CountAsync(userId, ct));
    }
}
