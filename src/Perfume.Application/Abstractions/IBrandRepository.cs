using Perfume.Domain.Entities;

namespace Perfume.Application.Abstractions;

public interface IBrandRepository
{
    Task<Brand?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<bool> ExistsAsync(Guid id, CancellationToken ct = default);
    Task<bool> SlugExistsAsync(string slug, Guid? excludeId, CancellationToken ct = default);
    Task AddAsync(Brand brand, CancellationToken ct = default);
}
