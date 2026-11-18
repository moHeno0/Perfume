using Perfume.Application.Catalog;

namespace Perfume.Application.Cart;

public enum CartResult
{
    Ok,
    QuantityAdjusted,
    NotFound,
    OutOfStock,
    CartFull
}

public sealed class CartService
{
    public const int MaxQuantityPerLine = 10;
    public const int MaxLines = 20;

    private readonly ICartStore _store;
    private readonly IPerfumeQueries _queries;

    public CartService(ICartStore store, IPerfumeQueries queries)
    {
        _store = store;
        _queries = queries;
    }

    public async Task<CartDto> GetAsync(CancellationToken ct = default)
    {
        var items = _store.Load();
        if (items.Count == 0)
            return CartDto.Empty;

        var ids = items.Select(i => i.VariantId).Distinct().ToList();
        var lines = await _queries.GetCartLinesAsync(ids, ct);
        var byId = lines.ToDictionary(l => l.VariantId);

        var result = new List<CartLineDto>();
        foreach (var item in items)
        {
            // Variant deleted or perfume unpublished: skip it.
            if (!byId.TryGetValue(item.VariantId, out var line))
                continue;

            var allowed = Math.Min(MaxQuantityPerLine, Math.Max(line.StockQuantity, 0));
            line.Quantity = Math.Clamp(item.Quantity, 0, allowed);
            result.Add(line);
        }

        return new CartDto(result);
    }

    public async Task<CartResult> AddAsync(Guid variantId, int quantity, CancellationToken ct = default)
    {
        var line = (await _queries.GetCartLinesAsync(new[] { variantId }, ct)).FirstOrDefault();
        if (line is null) return CartResult.NotFound;
        if (line.StockQuantity <= 0) return CartResult.OutOfStock;

        var items = _store.Load().ToList();
        var index = items.FindIndex(i => i.VariantId == variantId);

        if (index < 0 && items.Count >= MaxLines)
            return CartResult.CartFull;

        var current = index >= 0 ? items[index].Quantity : 0;
        var requested = current + Math.Clamp(quantity, 1, MaxQuantityPerLine);
        var allowed = Math.Min(MaxQuantityPerLine, line.StockQuantity);
        var finalQuantity = Math.Min(requested, allowed);

        var updated = new CartItem(variantId, finalQuantity);
        if (index >= 0) items[index] = updated; else items.Add(updated);

        _store.Save(items);
        return finalQuantity < requested ? CartResult.QuantityAdjusted : CartResult.Ok;
    }

    public async Task<CartResult> SetQuantityAsync(Guid variantId, int quantity, CancellationToken ct = default)
    {
        if (quantity <= 0)
        {
            Remove(variantId);
            return CartResult.Ok;
        }

        var line = (await _queries.GetCartLinesAsync(new[] { variantId }, ct)).FirstOrDefault();
        if (line is null)
        {
            Remove(variantId);
            return CartResult.NotFound;
        }

        if (line.StockQuantity <= 0) return CartResult.OutOfStock;

        var items = _store.Load().ToList();
        var index = items.FindIndex(i => i.VariantId == variantId);
        if (index < 0) return CartResult.NotFound;

        var allowed = Math.Min(MaxQuantityPerLine, line.StockQuantity);
        var finalQuantity = Math.Min(quantity, allowed);

        items[index] = new CartItem(variantId, finalQuantity);
        _store.Save(items);

        return finalQuantity < quantity ? CartResult.QuantityAdjusted : CartResult.Ok;
    }

    public void Remove(Guid variantId)
    {
        var items = _store.Load().Where(i => i.VariantId != variantId).ToList();
        _store.Save(items);
    }
}
