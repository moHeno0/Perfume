using Perfume.Application.Abstractions;
using Perfume.Domain.Entities;
using Perfume.Domain.Exceptions;

namespace Perfume.Application.Catalog;

public sealed record ImageUploadItem(string OriginalName, long Length, Func<Stream> Open);

public sealed class ProductImageService
{
    public const int MaxBytes = 5 * 1024 * 1024;

    private readonly IPerfumeRepository _perfumes;
    private readonly IImageStorage _storage;
    private readonly IUnitOfWork _unitOfWork;

    public ProductImageService(
        IPerfumeRepository perfumes, IImageStorage storage, IUnitOfWork unitOfWork)
    {
        _perfumes = perfumes;
        _storage = storage;
        _unitOfWork = unitOfWork;
    }

    public async Task<CatalogResult> AddAsync(
        Guid productId, IReadOnlyList<ImageUploadItem> items, CancellationToken ct = default)
    {
        if (items.Count == 0)
            return CatalogResult.Invalid("No files were selected.");

        var product = await _perfumes.GetByIdAsync(productId, ct);
        if (product is null)
            return CatalogResult.NotFound();

        if (product.Images.Count + items.Count > PerfumeProduct.MaxImages)
            return CatalogResult.Invalid($"A perfume can have at most {PerfumeProduct.MaxImages} images.");

        var savedNames = new List<string>();
        var rejected = 0;

        try
        {
            // Natural order by file name: frame_2 comes before frame_10.
            foreach (var item in items.OrderBy(i => i.OriginalName, NaturalStringComparer.Instance))
            {
                if (item.Length <= 0 || item.Length > MaxBytes)
                {
                    rejected++;
                    continue;
                }

                byte[]? bytes;
                await using (var stream = item.Open())
                {
                    bytes = await ReadLimitedAsync(stream, MaxBytes, ct);
                }

                var extension = bytes is null ? null : ImageSniffer.Detect(bytes);
                if (bytes is null || extension is null)
                {
                    rejected++;
                    continue;
                }

                savedNames.Add(await _storage.SaveAsync(bytes, extension, ct));
            }

            if (savedNames.Count == 0)
                return CatalogResult.Invalid("None of the files were valid images (JPEG, PNG or WebP, up to 5 MB each).");

            foreach (var name in savedNames)
                product.AddImage(name);

            await _unitOfWork.SaveChangesAsync(ct);
        }
        catch (Exception ex)
        {
            // Never leave orphan files on disk when the database part failed.
            foreach (var name in savedNames)
                await _storage.DeleteAsync(name, CancellationToken.None);

            if (ex is DomainException) return CatalogResult.Invalid(ex.Message);
            if (ex is ConcurrencyException) return CatalogResult.Conflict();
            throw;
        }

        var message = rejected == 0
            ? $"Uploaded {savedNames.Count} image(s)."
            : $"Uploaded {savedNames.Count} image(s); {rejected} rejected (JPEG, PNG or WebP up to 5 MB only).";

        return new CatalogResult(CatalogOutcome.Ok, productId, message);
    }

    public async Task<CatalogResult> RemoveAsync(Guid productId, Guid imageId, CancellationToken ct = default)
    {
        var product = await _perfumes.GetByIdAsync(productId, ct);
        if (product is null) return CatalogResult.NotFound();

        string fileName;
        try
        {
            fileName = product.RemoveImage(imageId);
            await _unitOfWork.SaveChangesAsync(ct);
        }
        catch (DomainException ex)
        {
            return CatalogResult.Invalid(ex.Message);
        }
        catch (ConcurrencyException)
        {
            return CatalogResult.Conflict();
        }

        await _storage.DeleteAsync(fileName, ct);
        return CatalogResult.Ok(productId);
    }

    public async Task<CatalogResult> MoveAsync(Guid productId, Guid imageId, int delta, CancellationToken ct = default)
    {
        var product = await _perfumes.GetByIdAsync(productId, ct);
        if (product is null) return CatalogResult.NotFound();

        try
        {
            product.MoveImage(imageId, Math.Clamp(delta, -1, 1));
            await _unitOfWork.SaveChangesAsync(ct);
            return CatalogResult.Ok(productId);
        }
        catch (DomainException ex)
        {
            return CatalogResult.Invalid(ex.Message);
        }
        catch (ConcurrencyException)
        {
            return CatalogResult.Conflict();
        }
    }

    public async Task<CatalogResult> SetSpinAsync(Guid productId, bool enabled, CancellationToken ct = default)
    {
        var product = await _perfumes.GetByIdAsync(productId, ct);
        if (product is null) return CatalogResult.NotFound();

        try
        {
            product.SetSpin360(enabled);
            await _unitOfWork.SaveChangesAsync(ct);
            return CatalogResult.Ok(productId);
        }
        catch (DomainException ex)
        {
            return CatalogResult.Invalid(ex.Message);
        }
        catch (ConcurrencyException)
        {
            return CatalogResult.Conflict();
        }
    }

    private static async Task<byte[]?> ReadLimitedAsync(Stream stream, int maxBytes, CancellationToken ct)
    {
        using var buffer = new MemoryStream();
        var chunk = new byte[81920];
        int read;

        while ((read = await stream.ReadAsync(chunk, ct)) > 0)
        {
            if (buffer.Length + read > maxBytes)
                return null;

            buffer.Write(chunk, 0, read);
        }

        return buffer.ToArray();
    }
}
