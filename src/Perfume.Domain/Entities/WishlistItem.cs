using Perfume.Domain.Common;
using Perfume.Domain.Exceptions;

namespace Perfume.Domain.Entities;

public sealed class WishlistItem : Entity
{
    public Guid UserId { get; private set; }
    public Guid PerfumeId { get; private set; }

    private WishlistItem() { }

    public static WishlistItem Create(Guid userId, Guid perfumeId)
    {
        if (userId == Guid.Empty) throw new DomainException("User is required.");
        if (perfumeId == Guid.Empty) throw new DomainException("Perfume is required.");

        return new WishlistItem { UserId = userId, PerfumeId = perfumeId };
    }
}
