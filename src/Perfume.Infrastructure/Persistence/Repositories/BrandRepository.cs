using Microsoft.EntityFrameworkCore;
using Perfume.Application.Abstractions;
using Perfume.Domain.Entities;

namespace Perfume.Infrastructure.Persistence.Repositories;

internal sealed class BrandRepository : IBrandRepository
{
    private readonly AppDbContext _db;

    public BrandRepository(AppDbContext db) => _db = db;

    public Task<Brand?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        _db.Brands.FirstOrDefaultAsync(b => b.Id == id, ct);

    public Task<bool> ExistsAsync(Guid id, CancellationToken ct = default) =>
        _db.Brands.AnyAsync(b => b.Id == id, ct);

    public Task<bool> SlugExistsAsync(string slug, Guid? excludeId, CancellationToken ct = default) =>
        _db.Brands.AnyAsync(b => b.Slug == slug && (excludeId == null || b.Id != excludeId), ct);

    public async Task AddAsync(Brand brand, CancellationToken ct = default) =>
        await _db.Brands.AddAsync(brand, ct);
}
