# playwright-dotnet-nunit

Test automation framework in **C# / .NET 8**: Playwright for .NET with NUnit for UI tests, `HttpClient` + System.Text.Json for API tests, against an **ASP.NET Core minimal API** demo shop that the suite boots on Kestrel (random port) once per run.

![Tests](https://github.com/hemanth361/playwright-dotnet-nunit/actions/workflows/ci.yml/badge.svg)

## Highlights

- **Page Object Model** (`Pages/`) with role/label/test-id locators and Playwright web-first `Expect` assertions.
- **API tests**: auth status codes and error bodies, malformed JSON, cart rules (accumulation, 1..10 limit, 404, delete, session isolation), response-shape contract, and a **concurrency test** firing 25 parallel adds to prove the server never exceeds the limit.
- **Hybrid tests**: seed the cart over HTTP, inject the session, assert in the browser.
- **Parallel fixtures** (`[assembly: Parallelizable(ParallelScope.Fixtures)]`), each test in an isolated browser context.
- **Traces on failure** attached to the NUnit result and uploaded from CI.
- **CI**: GitHub Actions matrix over Chromium, Firefox and WebKit, TRX results, per-browser summary.

## Bugs worth knowing about (all hit while building this)

1. NUnit `[SetUpFixture]` only applies to tests in its own namespace and below. Placed in `DemoShop.Tests.Support`, it never ran for `DemoShop.Tests.Api`/`.Ui`, so every test saw an empty base URL. It now lives in the root test namespace.
2. One WebKit login timed out waiting for a navigation event. The page object now waits on the `/api/login` response and polls the URL instead.
3. The UI had a stale-render race: a fast "Add to cart" could be overwritten by the slower initial cart load (caught by the Java sibling repo's CI). `shop.js` now drops out-of-order cart responses using a request sequence number.

## Run

```bash
dotnet build
pwsh tests/DemoShop.Tests/bin/Debug/net8.0/playwright.ps1 install chromium
dotnet test                              # chromium
BROWSER=webkit dotnet test               # or firefox
BASE_URL=http://localhost:5000 dotnet test   # point at a running instance
```
