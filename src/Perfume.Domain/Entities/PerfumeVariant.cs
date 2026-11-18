using Perfume.Domain.Common;
using Perfume.Domain.Exceptions;
using Perfume.Domain.ValueObjects;

namespace Perfume.Domain.Entities;

public sealed class PerfumeVariant : Entity
{
    public Guid PerfumeId { get; private set; }
    public int SizeMl { get; private set; }
    public Money Price { get; private set; }
    public int StockQuantity { get; private set; }

    private PerfumeVariant() { Price = null!; }

    internal PerfumeVariant(Guid perfumeId, int sizeMl, Money price, int stockQuantity)
    {
        PerfumeId = perfumeId;
        SizeMl = Guard.Positive(sizeMl, "Size");
        Price = price ?? throw new ArgumentNullException(nameof(price));
        StockQuantity = Guard.NotNegative(stockQuantity, "Stock");
    }

    public void ChangePrice(Money price)
    {
        Price = price ?? throw new ArgumentNullException(nameof(price));
        Touch();
    }

    public void SetStock(int quantity)
    {
        StockQuantity = Guard.NotNegative(quantity, "Stock");
        Touch();
    }

    public void AddStock(int quantity)
    {
        StockQuantity += Guard.Positive(quantity, "Quantity");
        Touch();
    }

    public void RemoveStock(int quantity)
    {
        Guard.Positive(quantity, "Quantity");

        if (quantity > StockQuantity)
            throw new DomainException("Insufficient stock.");

        StockQuantity -= quantity;
        Touch();
    }
}
