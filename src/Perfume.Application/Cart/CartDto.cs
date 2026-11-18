namespace Perfume.Application.Cart;

public sealed class CartDto
{
    public static readonly CartDto Empty = new(Array.Empty<CartLineDto>());

    public CartDto(IReadOnlyList<CartLineDto> lines)
    {
        Lines = lines;
        var available = lines.Where(l => l.IsAvailable).ToList();
        ItemCount = available.Sum(l => l.Quantity);
        Subtotal = available.Sum(l => l.LineTotal);
        Currency = lines.Select(l => l.Currency).FirstOrDefault() ?? "EGP";
    }

    public IReadOnlyList<CartLineDto> Lines { get; }
    public int ItemCount { get; }
    public decimal Subtotal { get; }
    public string Currency { get; }
}
