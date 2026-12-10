using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using DemoShop.Tests.Support;

namespace DemoShop.Tests.Api;

[TestFixture]
public class AuthApiTests
{
    [Test]
    public async Task LoginReturnsGuidToken()
    {
        var token = await ApiClient.LoginAsync();
        Assert.That(Guid.TryParse(token, out _), Is.True, token);
    }

    [TestCase("standard_user", "nope", HttpStatusCode.Unauthorized, "Invalid username or password")]
    [TestCase("ghost", "secret_pass", HttpStatusCode.Unauthorized, "Invalid username or password")]
    [TestCase("locked_user", "secret_pass", HttpStatusCode.Forbidden, "This account is locked")]
    public async Task RejectedLogins(string user, string pass, HttpStatusCode status, string error)
    {
        using var api = new ApiClient();
        var res = await api.Http.PostAsJsonAsync("/api/login", new { username = user, password = pass });
        var body = await res.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Multiple(() =>
        {
            Assert.That(res.StatusCode, Is.EqualTo(status));
            Assert.That(body.GetProperty("error").GetString(), Is.EqualTo(error));
        });
    }

    [TestCase("{}")]
    [TestCase("not json")]
    [TestCase("{\"username\":\"standard_user\"}")]
    public async Task MalformedBodyIs400(string raw)
    {
        using var api = new ApiClient();
        var res = await api.Http.PostAsync("/api/login",
            new StringContent(raw, Encoding.UTF8, "application/json"));
        Assert.That(res.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }
}
