using Perfume.Domain.Common;

namespace Perfume.Domain.Entities;

public sealed class ProductImage : Entity
{
    public Guid PerfumeId { get; private set; }
    public string FileName { get; private set; }
    public int SortOrder { get; private set; }

    private ProductImage() { FileName = string.Empty; }

    internal ProductImage(Guid perfumeId, string fileName, int sortOrder)
    {
        PerfumeId = perfumeId;
        FileName = Guard.NotEmpty(fileName, "File name", 100);
        SortOrder = sortOrder;
    }

    internal void SetOrder(int order)
    {
        SortOrder = order;
        Touch();
    }
}
