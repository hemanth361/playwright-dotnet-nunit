using NUnit.Framework.Interfaces;

namespace DemoShop.Tests.Support;

/// <summary>
/// Playwright.NUnit PageTest gives every test an isolated BrowserContext and Page; the browser
/// comes from the BROWSER env var (chromium | firefox | webkit). Traces are kept only on failure.
/// </summary>
public abstract class UiTestBase : PageTest
{
    public override BrowserNewContextOptions ContextOptions() => new()
    {
        BaseURL = TestServer.BaseUrl,
        ViewportSize = new() { Width = 1280, Height = 800 },
    };

    [SetUp]
    public async Task StartTracing() =>
        await Context.Tracing.StartAsync(new() { Screenshots = true, Snapshots = true });

    [TearDown]
    public async Task StopTracing()
    {
        var failed = TestContext.CurrentContext.Result.Outcome.Status == TestStatus.Failed;
        string? path = null;
        if (failed)
        {
            var name = string.Concat(TestContext.CurrentContext.Test.FullName
                .Select(c => char.IsLetterOrDigit(c) || c is '-' or '_' or '.' ? c : '_'));
            path = Path.Combine(TestContext.CurrentContext.WorkDirectory, "traces", name + ".zip");
        }
        await Context.Tracing.StopAsync(new() { Path = path });
        if (path is not null) TestContext.AddTestAttachment(path, "Playwright trace");
    }
}
