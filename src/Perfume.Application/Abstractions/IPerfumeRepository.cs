using Perfume.Domain.Entities;

namespace Perfume.Application.Abstractions;

public interface IPerfumeRepository
{
    Task<PerfumeProduct?> GetBySlugAsync(string slug, CancellationToken ct = default);
    Task<PerfumeProduct?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<IReadOnlyList<PerfumeProduct>> GetActiveAsync(CancellationToken ct = default);
    Task AddAsync(PerfumeProduct perfume, CancellationToken ct = default);

    /// <summary>Tracked variants (used when stock will be modified).</summary>
    Task<IReadOnlyList<PerfumeVariant>> GetVariantsAsync(
        IReadOnlyCollection<Guid> variantIds, CancellationToken ct = default);

    Task<bool> SlugExistsAsync(string slug, Guid? excludeId, CancellationToken ct = default);
}
