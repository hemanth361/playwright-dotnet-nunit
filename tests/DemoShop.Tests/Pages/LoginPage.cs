namespace DemoShop.Tests.Pages;

public class LoginPage(IPage page)
{
    public ILocator Username => page.GetByLabel("Username");
    public ILocator Password => page.GetByLabel("Password");
    public ILocator SignIn => page.GetByRole(AriaRole.Button, new() { Name = "Sign in" });
    public ILocator Error => page.GetByRole(AriaRole.Alert);

    public async Task<LoginPage> OpenAsync()
    {
        await page.GotoAsync("/");
        return this;
    }

    public async Task LoginAsAsync(string user, string pass)
    {
        await Username.FillAsync(user);
        await Password.FillAsync(pass);
        await SignIn.ClickAsync();
    }

    public async Task<ShopPage> LoginAsStandardUserAsync()
    {
        await LoginAsAsync("standard_user", "secret_pass");
        await page.WaitForURLAsync("**/shop.html");
        return new ShopPage(page);
    }
}
