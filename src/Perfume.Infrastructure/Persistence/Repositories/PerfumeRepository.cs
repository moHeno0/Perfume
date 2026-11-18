using Microsoft.EntityFrameworkCore;
using Perfume.Application.Abstractions;
using Perfume.Domain.Entities;

namespace Perfume.Infrastructure.Persistence.Repositories;

internal sealed class PerfumeRepository : IPerfumeRepository
{
    private readonly AppDbContext _db;

    public PerfumeRepository(AppDbContext db) => _db = db;

    public Task<PerfumeProduct?> GetBySlugAsync(string slug, CancellationToken ct = default) =>
        _db.Perfumes.Include(p => p.Variants)
            .FirstOrDefaultAsync(p => p.Slug == slug, ct);

    public Task<PerfumeProduct?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        _db.Perfumes.Include(p => p.Variants)
            .Include(p => p.Images)
            .FirstOrDefaultAsync(p => p.Id == id, ct);

    public async Task<IReadOnlyList<PerfumeProduct>> GetActiveAsync(CancellationToken ct = default) =>
        await _db.Perfumes.AsNoTracking()
            .Include(p => p.Variants)
            .Where(p => p.IsActive)
            .ToListAsync(ct);

    public async Task AddAsync(PerfumeProduct perfume, CancellationToken ct = default) =>
        await _db.Perfumes.AddAsync(perfume, ct);

    public async Task<IReadOnlyList<PerfumeVariant>> GetVariantsAsync(
        IReadOnlyCollection<Guid> variantIds, CancellationToken ct = default)
    {
        var ids = variantIds.ToList();
        return await _db.PerfumeVariants.Where(v => ids.Contains(v.Id)).ToListAsync(ct);
    }

    public Task<bool> SlugExistsAsync(string slug, Guid? excludeId, CancellationToken ct = default) =>
        _db.Perfumes.AnyAsync(p => p.Slug == slug && (excludeId == null || p.Id != excludeId), ct);
}
