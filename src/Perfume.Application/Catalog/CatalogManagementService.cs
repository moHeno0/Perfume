using Perfume.Application.Abstractions;
using Perfume.Domain.Common;
using Perfume.Domain.Entities;
using Perfume.Domain.Exceptions;
using Perfume.Domain.ValueObjects;

namespace Perfume.Application.Catalog;

public sealed class CatalogManagementService
{
    private const int NameMax = 200;
    private const int DescriptionMax = 1000;
    private const int MaxSizeMl = 5000;
    private const decimal MaxPrice = 10_000_000m;
    private const int MaxStock = 100_000;

    private const string SlugMessage = "Slug may contain lowercase letters, digits and single hyphens only.";

    private readonly IPerfumeRepository _perfumes;
    private readonly IBrandRepository _brands;
    private readonly IUnitOfWork _unitOfWork;

    public CatalogManagementService(
        IPerfumeRepository perfumes, IBrandRepository brands, IUnitOfWork unitOfWork)
    {
        _perfumes = perfumes;
        _brands = brands;
        _unitOfWork = unitOfWork;
    }

    // ---------- Products ----------

    public async Task<CatalogResult> CreateProductAsync(ProductInput input, CancellationToken ct = default)
    {
        if (!SlugRules.IsValid(input.Slug)) return CatalogResult.Invalid(SlugMessage);

        var slug = input.Slug.Trim().ToLowerInvariant();

        if (!await _brands.ExistsAsync(input.BrandId, ct)) return CatalogResult.BrandNotFound();
        if (await _perfumes.SlugExistsAsync(slug, null, ct)) return CatalogResult.SlugTaken();

        try
        {
            var product = new PerfumeProduct(
                new LocalizedText(input.NameAr, input.NameEn, NameMax),
                new LocalizedText(input.DescriptionAr, input.DescriptionEn, DescriptionMax),
                slug, input.BrandId, input.Gender, input.Concentration);

            await _perfumes.AddAsync(product, ct);
            return await SaveAsync(product.Id, ct);
        }
        catch (DomainException ex)
        {
            return CatalogResult.Invalid(ex.Message);
        }
    }

    public async Task<CatalogResult> UpdateProductAsync(Guid id, ProductInput input, CancellationToken ct = default)
    {
        if (!SlugRules.IsValid(input.Slug)) return CatalogResult.Invalid(SlugMessage);

        var product = await _perfumes.GetByIdAsync(id, ct);
        if (product is null) return CatalogResult.NotFound();

        var slug = input.Slug.Trim().ToLowerInvariant();

        if (!await _brands.ExistsAsync(input.BrandId, ct)) return CatalogResult.BrandNotFound();
        if (await _perfumes.SlugExistsAsync(slug, id, ct)) return CatalogResult.SlugTaken();

        try
        {
            product.UpdateDetails(
                new LocalizedText(input.NameAr, input.NameEn, NameMax),
                new LocalizedText(input.DescriptionAr, input.DescriptionEn, DescriptionMax),
                slug, input.BrandId, input.Gender, input.Concentration);

            return await SaveAsync(id, ct);
        }
        catch (DomainException ex)
        {
            return CatalogResult.Invalid(ex.Message);
        }
    }

    public async Task<CatalogResult> SetPublishedAsync(Guid id, bool publish, CancellationToken ct = default)
    {
        var product = await _perfumes.GetByIdAsync(id, ct);
        if (product is null) return CatalogResult.NotFound();

        try
        {
            if (publish) product.Publish(); else product.Unpublish();
            return await SaveAsync(id, ct);
        }
        catch (DomainException ex)
        {
            return CatalogResult.Invalid(ex.Message);
        }
    }

    // ---------- Variants ----------

    public async Task<CatalogResult> AddVariantAsync(
        Guid productId, int sizeMl, decimal price, int stock, CancellationToken ct = default)
    {
        var invalid = ValidateVariantValues(price, stock, sizeMl);
        if (invalid is not null) return invalid;

        var product = await _perfumes.GetByIdAsync(productId, ct);
        if (product is null) return CatalogResult.NotFound();

        try
        {
            product.AddVariant(sizeMl, new Money(price), stock);
            return await SaveAsync(productId, ct);
        }
        catch (DomainException ex)
        {
            return CatalogResult.Invalid(ex.Message);
        }
    }

    public async Task<CatalogResult> UpdateVariantAsync(
        Guid productId, Guid variantId, decimal price, int stock, CancellationToken ct = default)
    {
        var invalid = ValidateVariantValues(price, stock, null);
        if (invalid is not null) return invalid;

        var product = await _perfumes.GetByIdAsync(productId, ct);
        if (product is null) return CatalogResult.NotFound();

        try
        {
            var variant = product.GetVariant(variantId);
            variant.ChangePrice(new Money(price));
            variant.SetStock(stock);
            return await SaveAsync(productId, ct);
        }
        catch (DomainException ex)
        {
            return CatalogResult.Invalid(ex.Message);
        }
    }

    public async Task<CatalogResult> RemoveVariantAsync(
        Guid productId, Guid variantId, CancellationToken ct = default)
    {
        var product = await _perfumes.GetByIdAsync(productId, ct);
        if (product is null) return CatalogResult.NotFound();

        try
        {
            product.RemoveVariant(variantId);
            return await SaveAsync(productId, ct);
        }
        catch (DomainException ex)
        {
            return CatalogResult.Invalid(ex.Message);
        }
    }

    // ---------- Brands ----------

    public async Task<CatalogResult> CreateBrandAsync(BrandInput input, CancellationToken ct = default)
    {
        if (!SlugRules.IsValid(input.Slug)) return CatalogResult.Invalid(SlugMessage);

        var slug = input.Slug.Trim().ToLowerInvariant();
        if (await _brands.SlugExistsAsync(slug, null, ct)) return CatalogResult.SlugTaken();

        try
        {
            var brand = new Brand(new LocalizedText(input.NameAr, input.NameEn, NameMax), slug);
            await _brands.AddAsync(brand, ct);
            return await SaveAsync(brand.Id, ct);
        }
        catch (DomainException ex)
        {
            return CatalogResult.Invalid(ex.Message);
        }
    }

    public async Task<CatalogResult> UpdateBrandAsync(Guid id, BrandInput input, CancellationToken ct = default)
    {
        if (!SlugRules.IsValid(input.Slug)) return CatalogResult.Invalid(SlugMessage);

        var brand = await _brands.GetByIdAsync(id, ct);
        if (brand is null) return CatalogResult.NotFound();

        var slug = input.Slug.Trim().ToLowerInvariant();
        if (await _brands.SlugExistsAsync(slug, id, ct)) return CatalogResult.SlugTaken();

        try
        {
            brand.Update(new LocalizedText(input.NameAr, input.NameEn, NameMax), slug);
            return await SaveAsync(id, ct);
        }
        catch (DomainException ex)
        {
            return CatalogResult.Invalid(ex.Message);
        }
    }

    // ---------- Helpers ----------

    private static CatalogResult? ValidateVariantValues(decimal price, int stock, int? sizeMl)
    {
        if (price <= 0 || price > MaxPrice) return CatalogResult.Invalid("Price is out of range.");
        if (stock < 0 || stock > MaxStock) return CatalogResult.Invalid("Stock is out of range.");
        if (sizeMl is { } s && (s <= 0 || s > MaxSizeMl)) return CatalogResult.Invalid("Size is out of range.");
        return null;
    }

    private async Task<CatalogResult> SaveAsync(Guid id, CancellationToken ct)
    {
        try
        {
            await _unitOfWork.SaveChangesAsync(ct);
            return CatalogResult.Ok(id);
        }
        catch (ConcurrencyException)
        {
            return CatalogResult.Conflict();
        }
    }
}
