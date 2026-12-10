namespace DemoShop.Tests.Pages;

public class ShopPage(IPage page)
{
    public ILocator CartCount => page.GetByTestId("cart-count");
    public ILocator CartTotal => page.GetByTestId("cart-total");
    public ILocator CartError => page.Locator("#cart-error");
    public ILocator Product(int id) => page.GetByTestId($"product-{id}");
    public ILocator CartItem(int id) => page.GetByTestId($"cart-item-{id}");

    public async Task<ShopPage> OpenAsync()
    {
        await page.GotoAsync("/shop.html");
        return this;
    }

    /// <summary>Clicks "Add to cart" and waits for the API call so quick adds can't race.</summary>
    public async Task<ShopPage> AddAsync(int productId)
    {
        await page.RunAndWaitForResponseAsync(
            () => Product(productId).GetByRole(AriaRole.Button, new() { Name = "Add to cart" }).ClickAsync(),
            r => r.Url.EndsWith("/api/cart") && r.Request.Method == "POST");
        return this;
    }

    public async Task<ShopPage> RemoveAsync(int productId)
    {
        await page.RunAndWaitForResponseAsync(
            () => CartItem(productId).GetByRole(AriaRole.Button, new() { Name = "Remove" }).ClickAsync(),
            r => r.Url.EndsWith("/api/cart") && r.Request.Method == "GET");
        return this;
    }

    public Task SignOutAsync() => page.GetByRole(AriaRole.Button, new() { Name = "Sign out" }).ClickAsync();
}
