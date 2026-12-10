using DemoShop.Tests.Pages;
using DemoShop.Tests.Support;

namespace DemoShop.Tests.Ui;

[TestFixture]
public class CartTests : UiTestBase
{
    async Task<ShopPage> SignedInShop() =>
        await (await new LoginPage(Page).OpenAsync()).LoginAsStandardUserAsync();

    [Test]
    public async Task AddingProductsUpdatesBadgeLinesAndTotal()
    {
        var shop = await SignedInShop();
        await shop.AddAsync(1);
        await shop.AddAsync(2);
        await shop.AddAsync(1);
        await Expect(shop.CartCount).ToHaveTextAsync("3");
        await Expect(shop.CartItem(1).Locator(".qty")).ToHaveTextAsync("2");
        await Expect(shop.CartItem(1).Locator(".line")).ToHaveTextAsync("$99.98");
        await Expect(shop.CartTotal).ToHaveTextAsync("$125.97");
    }

    [Test]
    public async Task RemovingALineRecalculatesTotal()
    {
        var shop = await SignedInShop();
        await shop.AddAsync(3);
        await shop.AddAsync(4);
        await Expect(shop.CartTotal).ToHaveTextAsync("$169.98");
        await shop.RemoveAsync(3);
        await Expect(shop.CartItem(3)).ToHaveCountAsync(0);
        await Expect(shop.CartTotal).ToHaveTextAsync("$39.99");
    }

    [Test]
    public async Task QuantityLimitIsEnforcedInUi()
    {
        var shop = await SignedInShop();
        for (var i = 1; i <= ShopLimits.MaxQty; i++)
        {
            await shop.AddAsync(2);
            await Expect(shop.CartCount).ToHaveTextAsync(i.ToString());
        }
        await shop.AddAsync(2);
        await Expect(shop.CartError).ToHaveTextAsync("qty must be 1..10 per product");
        await Expect(shop.CartCount).ToHaveTextAsync("10");
    }

    [Test, Description("API setup, UI assertion: seeds the cart over HTTP, then checks the page")]
    public async Task ApiSeededCartIsRendered()
    {
        var token = await ApiClient.LoginAsync();
        using (var api = new ApiClient(token))
        {
            (await api.AddAsync(1, 2)).EnsureSuccessStatusCode();
            (await api.AddAsync(4, 1)).EnsureSuccessStatusCode();
        }
        await Context.AddInitScriptAsync($"localStorage.setItem('token', '{token}')");
        var shop = await new ShopPage(Page).OpenAsync();
        await Expect(shop.CartCount).ToHaveTextAsync("3");
        await Expect(shop.CartTotal).ToHaveTextAsync("$139.97");
    }
}

static class ShopLimits
{
    public const int MaxQty = DemoShop.Api.ShopApp.MaxQty;
}
