using System.Text.RegularExpressions;
using DemoShop.Tests.Pages;
using DemoShop.Tests.Support;

namespace DemoShop.Tests.Ui;

[TestFixture]
public class LoginTests : UiTestBase
{
    [Test]
    public async Task ValidUserLandsOnProducts()
    {
        var shop = await (await new LoginPage(Page).OpenAsync()).LoginAsStandardUserAsync();
        await Expect(Page).ToHaveURLAsync(new Regex(@"/shop\.html$"));
        await Expect(shop.Product(1)).ToContainTextAsync("Mechanical Keyboard");
        await Expect(shop.CartCount).ToHaveTextAsync("0");
    }

    [TestCase("standard_user", "wrong_pass", "Invalid username or password")]
    [TestCase("nobody", "secret_pass", "Invalid username or password")]
    [TestCase("locked_user", "secret_pass", "This account is locked")]
    [TestCase("", "", "Invalid username or password")]
    public async Task InvalidLoginShowsError(string user, string pass, string message)
    {
        var login = await new LoginPage(Page).OpenAsync();
        await login.LoginAsAsync(user, pass);
        await Expect(login.Error).ToBeVisibleAsync();
        await Expect(login.Error).ToHaveTextAsync(message);
        await Expect(Page).ToHaveURLAsync(new Regex("/$"));
    }

    [Test]
    public async Task ShopRedirectsToSignInWithoutSession()
    {
        await Page.GotoAsync("/shop.html");
        await Expect(Page).ToHaveURLAsync(new Regex("/$"));
    }

    [Test]
    public async Task SignOutClearsSession()
    {
        var shop = await (await new LoginPage(Page).OpenAsync()).LoginAsStandardUserAsync();
        await shop.SignOutAsync();
        await Expect(Page).ToHaveURLAsync(new Regex("/$"));
        await Page.GotoAsync("/shop.html");
        await Expect(Page).ToHaveURLAsync(new Regex("/$"));
    }
}
