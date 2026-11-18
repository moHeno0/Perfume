using System.Text.Json;
using Perfume.Application.Cart;

namespace Perfume.Web.Features.Cart;

public sealed class SessionCartStore : ICartStore
{
    private const string Key = "cart.v1";

    private readonly IHttpContextAccessor _http;

    public SessionCartStore(IHttpContextAccessor http) => _http = http;

    public IReadOnlyList<CartItem> Load()
    {
        var session = _http.HttpContext?.Session;
        var json = session?.GetString(Key);

        if (string.IsNullOrEmpty(json))
            return Array.Empty<CartItem>();

        try
        {
            return JsonSerializer.Deserialize<List<CartItem>>(json) ?? new List<CartItem>();
        }
        catch (JsonException)
        {
            return Array.Empty<CartItem>();
        }
    }

    public void Save(IReadOnlyList<CartItem> items)
    {
        var session = _http.HttpContext?.Session
            ?? throw new InvalidOperationException("Session is not available.");

        session.SetString(Key, JsonSerializer.Serialize(items));
    }
}
