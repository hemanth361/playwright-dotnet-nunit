using System.Collections.Concurrent;
using System.Text.Json;

namespace DemoShop.Api;

public record Product(int Id, string Name, int PriceCents);
public record LoginRequest(string? Username, string? Password);
public record CartAdd(int? ProductId, int? Qty);
public record CartLine(int ProductId, string Name, int Qty, int LineTotalCents);
public record CartView(IReadOnlyList<CartLine> Items, int TotalCents);

/// <summary>Demo shop (static UI + JSON API): the system under test.</summary>
public static class ShopApp
{
    public const int MaxQty = 10;

    public static readonly IReadOnlyList<Product> Products =
    [
        new(1, "Mechanical Keyboard", 4999),
        new(2, "USB-C Hub", 2599),
        new(3, "Noise Cancelling Headphones", 12999),
        new(4, "Webcam 1080p", 3999),
    ];

    static readonly Dictionary<string, string> Users = new()
    {
        ["standard_user"] = "secret_pass",
        ["locked_user"] = "secret_pass",
    };

    public static WebApplication Build(string[] args)
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            Args = args,
            ContentRootPath = AppContext.BaseDirectory,
            WebRootPath = Path.Combine(AppContext.BaseDirectory, "wwwroot"),
        });
        builder.Logging.SetMinimumLevel(LogLevel.Warning);
        builder.Services.ConfigureHttpJsonOptions(o =>
            o.SerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase);
        var app = builder.Build();
        var carts = new ConcurrentDictionary<string, ConcurrentDictionary<int, int>>();

        app.UseDefaultFiles();
        app.UseStaticFiles();

        app.MapPost("/api/login", async (HttpRequest req) =>
        {
            LoginRequest? body;
            try { body = await req.ReadFromJsonAsync<LoginRequest>(); }
            catch (Exception e) when (e is JsonException or BadHttpRequestException or InvalidOperationException) { body = null; }
            if (body?.Username is null || body.Password is null)
                return Results.BadRequest(new { error = "username and password are required" });
            if (!Users.TryGetValue(body.Username, out var pw) || pw != body.Password)
                return Results.Json(new { error = "Invalid username or password" }, statusCode: 401);
            if (body.Username == "locked_user")
                return Results.Json(new { error = "This account is locked" }, statusCode: 403);
            var token = Guid.NewGuid().ToString();
            carts[token] = new ConcurrentDictionary<int, int>();
            return Results.Ok(new { token });
        });

        app.MapGet("/api/products", () => Products);

        ConcurrentDictionary<int, int>? CartFor(HttpRequest req)
        {
            var auth = req.Headers.Authorization.ToString();
            return auth.StartsWith("Bearer ") && carts.TryGetValue(auth[7..], out var c) ? c : null;
        }

        CartView View(ConcurrentDictionary<int, int> cart)
        {
            var lines = Products.Where(p => cart.ContainsKey(p.Id))
                .Select(p => new CartLine(p.Id, p.Name, cart[p.Id], cart[p.Id] * p.PriceCents))
                .ToList();
            return new CartView(lines, lines.Sum(l => l.LineTotalCents));
        }

        var unauthorized = Results.Json(new { error = "missing or invalid token" }, statusCode: 401);

        app.MapGet("/api/cart", (HttpRequest req) =>
            CartFor(req) is { } cart ? Results.Ok(View(cart)) : unauthorized);

        app.MapPost("/api/cart", async (HttpRequest req) =>
        {
            if (CartFor(req) is not { } cart) return unauthorized;
            CartAdd? body;
            try { body = await req.ReadFromJsonAsync<CartAdd>(); }
            catch (Exception e) when (e is JsonException or BadHttpRequestException or InvalidOperationException) { body = null; }
            if (body?.ProductId is not int id || body.Qty is not int qty)
                return Results.BadRequest(new { error = "productId and qty must be integers" });
            if (Products.All(p => p.Id != id))
                return Results.NotFound(new { error = $"unknown product {id}" });
            lock (cart)
            {
                var newQty = cart.GetValueOrDefault(id) + qty;
                if (qty < 1 || newQty > MaxQty)
                    return Results.BadRequest(new { error = $"qty must be 1..{MaxQty} per product" });
                cart[id] = newQty;
            }
            return Results.Json(View(cart), statusCode: 201);
        });

        app.MapDelete("/api/cart/{id:int}", (HttpRequest req, int id) =>
        {
            if (CartFor(req) is not { } cart) return unauthorized;
            cart.TryRemove(id, out _);
            return Results.NoContent();
        });

        app.MapDelete("/api/cart", (HttpRequest req) =>
        {
            if (CartFor(req) is not { } cart) return unauthorized;
            cart.Clear();
            return Results.NoContent();
        });

        return app;
    }
}
