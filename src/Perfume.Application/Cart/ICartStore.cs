namespace Perfume.Application.Cart;

public interface ICartStore
{
    IReadOnlyList<CartItem> Load();
    void Save(IReadOnlyList<CartItem> items);
}
