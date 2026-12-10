using DemoShop.Api;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.Extensions.DependencyInjection;

namespace DemoShop.Tests;

// Root namespace on purpose: an NUnit SetUpFixture only covers tests in its own namespace and below.

/// <summary>Starts the real app on Kestrel (random port) once for the whole test run.</summary>
[SetUpFixture]
public class TestServer
{
    static WebApplication? _app;
    public static string BaseUrl { get; private set; } = "";

    [OneTimeSetUp]
    public async Task StartAsync()
    {
        var external = Environment.GetEnvironmentVariable("BASE_URL");
        if (!string.IsNullOrWhiteSpace(external))
        {
            BaseUrl = external.TrimEnd('/');
            return;
        }
        _app = ShopApp.Build(["--urls", "http://127.0.0.1:0"]);
        await _app.StartAsync();
        BaseUrl = _app.Services.GetRequiredService<IServer>()
            .Features.Get<IServerAddressesFeature>()!.Addresses.First();
        TestContext.Progress.WriteLine($"Demo shop running at {BaseUrl}");
    }

    [OneTimeTearDown]
    public async Task StopAsync()
    {
        if (_app is not null) await _app.DisposeAsync();
    }
}
