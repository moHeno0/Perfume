using Perfume.Domain.Common;
using Perfume.Domain.Enums;
using Perfume.Domain.Exceptions;
using Perfume.Domain.ValueObjects;

namespace Perfume.Domain.Entities;

public sealed class PerfumeProduct : Entity
{
    public const int MaxImages = 40;
    public const int MinSpinFrames = 4;

    private readonly List<PerfumeVariant> _variants = new();
    private readonly List<ProductImage> _images = new();

    public LocalizedText Name { get; private set; }
    public LocalizedText Description { get; private set; }
    public string Slug { get; private set; }
    public Guid BrandId { get; private set; }
    public Gender Gender { get; private set; }
    public Concentration Concentration { get; private set; }
    public bool IsActive { get; private set; }

    public bool Spin360 { get; private set; }

    public IReadOnlyCollection<PerfumeVariant> Variants => _variants.AsReadOnly();
    public IReadOnlyCollection<ProductImage> Images => _images.AsReadOnly();

    private PerfumeProduct() { Name = null!; Description = null!; Slug = null!; }

    public PerfumeProduct(
        LocalizedText name,
        LocalizedText description,
        string slug,
        Guid brandId,
        Gender gender,
        Concentration concentration)
    {
        Name = name ?? throw new ArgumentNullException(nameof(name));
        Description = description ?? throw new ArgumentNullException(nameof(description));
        Slug = Guard.NotEmpty(slug, "Slug", 150).ToLowerInvariant();
        BrandId = brandId;
        Gender = gender;
        Concentration = concentration;
        IsActive = false;
    }

    public void UpdateDetails(
        LocalizedText name,
        LocalizedText description,
        string slug,
        Guid brandId,
        Gender gender,
        Concentration concentration)
    {
        Name = name ?? throw new ArgumentNullException(nameof(name));
        Description = description ?? throw new ArgumentNullException(nameof(description));
        Slug = Guard.NotEmpty(slug, "Slug", 150).ToLowerInvariant();
        BrandId = brandId;
        Gender = gender;
        Concentration = concentration;
        Touch();
    }

    public PerfumeVariant AddVariant(int sizeMl, Money price, int stockQuantity)
    {
        if (_variants.Any(v => v.SizeMl == sizeMl))
            throw new DomainException($"A {sizeMl}ml variant already exists.");

        var variant = new PerfumeVariant(Id, sizeMl, price, stockQuantity);
        _variants.Add(variant);
        Touch();
        return variant;
    }

    public PerfumeVariant GetVariant(Guid variantId) =>
        _variants.FirstOrDefault(v => v.Id == variantId)
        ?? throw new DomainException("Variant not found.");

    public void RemoveVariant(Guid variantId)
    {
        var variant = GetVariant(variantId);

        if (IsActive && _variants.Count == 1)
            throw new DomainException("A published perfume must keep at least one size. Unpublish it first.");

        _variants.Remove(variant);
        Touch();
    }

    public ProductImage AddImage(string fileName)
    {
        if (_images.Count >= MaxImages)
            throw new DomainException($"A perfume can have at most {MaxImages} images.");

        var next = _images.Count == 0 ? 0 : _images.Max(i => i.SortOrder) + 1;
        var image = new ProductImage(Id, fileName, next);

        _images.Add(image);
        Touch();
        return image;
    }

    /// <summary>Removes the image and returns its file name so the caller can delete the file.</summary>
    public string RemoveImage(Guid imageId)
    {
        var image = _images.FirstOrDefault(i => i.Id == imageId)
            ?? throw new DomainException("Image not found.");

        _images.Remove(image);

        var ordered = _images.OrderBy(i => i.SortOrder).ToList();
        for (var k = 0; k < ordered.Count; k++)
        {
            if (ordered[k].SortOrder != k)
                ordered[k].SetOrder(k);
        }

        if (_images.Count < MinSpinFrames)
            Spin360 = false;

        Touch();
        return image.FileName;
    }

    public void MoveImage(Guid imageId, int delta)
    {
        var ordered = _images.OrderBy(i => i.SortOrder).ToList();
        var index = ordered.FindIndex(i => i.Id == imageId);

        if (index < 0)
            throw new DomainException("Image not found.");

        var target = Math.Clamp(index + delta, 0, ordered.Count - 1);
        if (target == index)
            return;

        (ordered[index], ordered[target]) = (ordered[target], ordered[index]);

        for (var k = 0; k < ordered.Count; k++)
            ordered[k].SetOrder(k);

        Touch();
    }

    public void SetSpin360(bool enabled)
    {
        if (enabled && _images.Count < MinSpinFrames)
            throw new DomainException($"360° spin needs at least {MinSpinFrames} images.");

        Spin360 = enabled;
        Touch();
    }

    public void Publish()
    {
        if (_variants.Count == 0)
            throw new DomainException("Cannot publish a perfume without variants.");

        IsActive = true;
        Touch();
    }

    public void Unpublish()
    {
        IsActive = false;
        Touch();
    }
}
