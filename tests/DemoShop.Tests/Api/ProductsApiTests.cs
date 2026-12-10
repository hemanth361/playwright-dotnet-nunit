using System.Net.Http.Json;
using DemoShop.Tests.Support;

namespace DemoShop.Tests.Api;

[TestFixture]
public class ProductsApiTests
{
    [Test]
    public async Task ProductsHaveUniqueIdsAndPositivePrices()
    {
        using var api = new ApiClient();
        var products = await api.Http.GetFromJsonAsync<List<ProductDto>>("/api/products", ApiClient.Json);
        Assert.That(products, Has.Count.EqualTo(4));
        Assert.That(products!.Select(p => p.Id), Is.Unique);
        Assert.That(products.Select(p => p.PriceCents), Has.All.GreaterThan(0));
        Assert.That(products.Select(p => p.Name), Has.None.Empty);
    }

    [Test]
    public async Task ProductsContractHasExactlyTheDocumentedFields()
    {
        using var api = new ApiClient();
        var raw = await api.Http.GetFromJsonAsync<List<Dictionary<string, object>>>("/api/products");
        foreach (var p in raw!)
            Assert.That(p.Keys, Is.EquivalentTo(new[] { "id", "name", "priceCents" }));
    }
}
