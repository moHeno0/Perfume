using Perfume.Domain.Common;
using Perfume.Domain.ValueObjects;

namespace Perfume.Domain.Entities;

public sealed class Brand : Entity
{
    public LocalizedText Name { get; private set; }
    public string Slug { get; private set; }

    private Brand() { Name = null!; Slug = null!; }

    public Brand(LocalizedText name, string slug)
    {
        Name = name ?? throw new ArgumentNullException(nameof(name));
        Slug = Guard.NotEmpty(slug, "Slug", 100).ToLowerInvariant();
    }

    public void Rename(LocalizedText name)
    {
        Name = name ?? throw new ArgumentNullException(nameof(name));
        Touch();
    }

    public void Update(LocalizedText name, string slug)
    {
        Name = name ?? throw new ArgumentNullException(nameof(name));
        Slug = Guard.NotEmpty(slug, "Slug", 100).ToLowerInvariant();
        Touch();
    }
}
