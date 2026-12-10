using System.Net;
using System.Net.Http.Json;
using DemoShop.Tests.Support;

namespace DemoShop.Tests.Api;

[TestFixture]
public class CartApiTests
{
    ApiClient _api = null!;

    [SetUp]
    public async Task Login() => _api = new ApiClient(await ApiClient.LoginAsync());

    [TearDown]
    public void Dispose() => _api?.Dispose();

    [Test]
    public async Task CartRequiresValidToken()
    {
        using var anon = new ApiClient();
        using var bogus = new ApiClient("not-a-real-token");
        Assert.That((await anon.Http.GetAsync("/api/cart")).StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
        Assert.That((await bogus.Http.GetAsync("/api/cart")).StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [Test]
    public async Task NewCartIsEmpty()
    {
        var cart = await _api.CartAsync();
        Assert.That(cart.Items, Is.Empty);
        Assert.That(cart.TotalCents, Is.Zero);
    }

    [Test]
    public async Task AddingSameProductAccumulates()
    {
        (await _api.AddAsync(2, 2)).EnsureSuccessStatusCode();
        var res = await _api.AddAsync(2, 3);
        var cart = await res.Content.ReadFromJsonAsync<CartDto>(ApiClient.Json);
        Assert.Multiple(() =>
        {
            Assert.That(res.StatusCode, Is.EqualTo(HttpStatusCode.Created));
            Assert.That(cart!.Items.Single().Qty, Is.EqualTo(5));
            Assert.That(cart.Items.Single().LineTotalCents, Is.EqualTo(5 * 2599));
            Assert.That(cart.TotalCents, Is.EqualTo(5 * 2599));
        });
    }

    [TestCase(0)]
    [TestCase(-1)]
    [TestCase(11)]
    public async Task InvalidQuantityIs400AndCartUnchanged(int qty)
    {
        Assert.That((await _api.AddAsync(1, qty)).StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That((await _api.CartAsync()).Items, Is.Empty);
    }

    [Test]
    public async Task CumulativeQuantityAboveLimitIs400()
    {
        (await _api.AddAsync(1, 10)).EnsureSuccessStatusCode();
        Assert.That((await _api.AddAsync(1, 1)).StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That((await _api.CartAsync()).Items.Single().Qty, Is.EqualTo(10));
    }

    [Test]
    public async Task UnknownProductIs404() =>
        Assert.That((await _api.AddAsync(999, 1)).StatusCode, Is.EqualTo(HttpStatusCode.NotFound));

    [Test]
    public async Task DeleteLineThenClear()
    {
        (await _api.AddAsync(1, 1)).EnsureSuccessStatusCode();
        (await _api.AddAsync(3, 1)).EnsureSuccessStatusCode();
        Assert.That((await _api.Http.DeleteAsync("/api/cart/1")).StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
        var cart = await _api.CartAsync();
        Assert.That(cart.Items.Select(i => i.ProductId), Is.EqualTo(new[] { 3 }));
        Assert.That(cart.TotalCents, Is.EqualTo(12999));
        Assert.That((await _api.Http.DeleteAsync("/api/cart")).StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
        Assert.That((await _api.CartAsync()).Items, Is.Empty);
    }

    [Test]
    public async Task CartsAreIsolatedBetweenSessions()
    {
        using var other = new ApiClient(await ApiClient.LoginAsync());
        (await _api.AddAsync(4, 1)).EnsureSuccessStatusCode();
        Assert.That((await other.CartAsync()).Items, Is.Empty);
    }

    [Test]
    public async Task ConcurrentAddsNeverExceedLimit()
    {
        var results = await Task.WhenAll(Enumerable.Range(0, 25).Select(_ => _api.AddAsync(2, 1)));
        Assert.That(results.Count(r => r.StatusCode == HttpStatusCode.Created), Is.EqualTo(10));
        Assert.That((await _api.CartAsync()).Items.Single().Qty, Is.EqualTo(10));
    }
}
