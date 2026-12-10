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
        await Username.FillAsync("standard_user");
        await Password.FillAsync("secret_pass");
        // Wait on the login API, then poll the URL: steadier on WebKit than waiting for a load event.
        var res = await page.RunAndWaitForResponseAsync(() => SignIn.ClickAsync(),
            r => r.Url.EndsWith("/api/login"));
        Assert.That(res.Status, Is.EqualTo(200), "login API failed");
        await Expect(page).ToHaveURLAsync(new System.Text.RegularExpressions.Regex(@"/shop\.html$"));
        return new ShopPage(page);
    }
}
