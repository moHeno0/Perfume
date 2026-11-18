namespace Perfume.Application.Cart;

/// <summary>What we store in the session: ids and quantities only. Prices always come from the database.</summary>
public sealed record CartItem(Guid VariantId, int Quantity);
