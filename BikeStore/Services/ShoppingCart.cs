using System.Security.Claims;
using System.Text.Json;

namespace BikeStore.Services;

public sealed class ShoppingCart(IHttpContextAccessor accessor)
{
    private HttpContext Context => accessor.HttpContext!;
    private string Key => "cart:" + (Context.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "guest");

    public Dictionary<int, int> Read()
    {
        var json = Context.Session.GetString(Key);
        if (json == null && Key != "cart:guest")
        {
            json = Context.Session.GetString("cart:guest");
            if (json != null)
            {
                Context.Session.SetString(Key, json);
                Context.Session.Remove("cart:guest");
            }
        }
        return json == null ? new() : JsonSerializer.Deserialize<Dictionary<int, int>>(json)!;
    }

    public void Save(Dictionary<int, int> items)
    {
        if (items.Count == 0) Context.Session.Remove(Key);
        else Context.Session.SetString(Key, JsonSerializer.Serialize(items));
    }
}
