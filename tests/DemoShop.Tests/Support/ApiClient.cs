using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace DemoShop.Tests.Support;

/// <summary>Thin typed HTTP client for API tests and for fast UI test setup.</summary>
public sealed class ApiClient : IDisposable
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    public HttpClient Http { get; }

    public ApiClient(string? token = null)
    {
        Http = new HttpClient { BaseAddress = new Uri(TestServer.BaseUrl) };
        if (token is not null)
            Http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
    }

    public static async Task<string> LoginAsync(string user = "standard_user", string pass = "secret_pass")
    {
        using var api = new ApiClient();
        var res = await api.Http.PostAsJsonAsync("/api/login", new { username = user, password = pass });
        res.EnsureSuccessStatusCode();
        var body = await res.Content.ReadFromJsonAsync<JsonElement>();
        return body.GetProperty("token").GetString()!;
    }

    public Task<HttpResponseMessage> AddAsync(int productId, int qty) =>
        Http.PostAsJsonAsync("/api/cart", new { productId, qty });

    public async Task<CartDto> CartAsync() =>
        (await Http.GetFromJsonAsync<CartDto>("/api/cart", Json))!;

    public void Dispose() => Http.Dispose();
}

public record CartLineDto(int ProductId, string Name, int Qty, int LineTotalCents);
public record CartDto(List<CartLineDto> Items, int TotalCents);
public record ProductDto(int Id, string Name, int PriceCents);
