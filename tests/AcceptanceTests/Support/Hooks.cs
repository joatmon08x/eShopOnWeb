using Microsoft.AspNetCore.Mvc.Testing;
using Reqnroll;

namespace Microsoft.eShopWeb.AcceptanceTests.Support;

/// <summary>
/// Shared hosts for the characterization suite. One Web + one PublicApi factory per test run.
/// Scenarios use fresh HttpClients; assembly disables parallelization.
/// </summary>
[Binding]
public sealed class TestRunHooks
{
    public static WebTestApplication WebApp { get; private set; } = null!;
    public static PublicApiTestApplication PublicApiApp { get; private set; } = null!;

    [BeforeTestRun]
    public static void BeforeTestRun()
    {
        WebApp = new WebTestApplication();
        PublicApiApp = new PublicApiTestApplication();
    }

    [AfterTestRun]
    public static void AfterTestRun()
    {
        WebApp?.Dispose();
        PublicApiApp?.Dispose();
    }
}

[Binding]
public sealed class ScenarioHooks
{
    private readonly ScenarioContext _scenarioContext;

    public ScenarioHooks(ScenarioContext scenarioContext)
    {
        _scenarioContext = scenarioContext;
    }

    [BeforeScenario]
    public void BeforeScenario()
    {
        var webClient = TestRunHooks.WebApp.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = true
        });

        var webClientNoRedirect = TestRunHooks.WebApp.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        var apiClient = TestRunHooks.PublicApiApp.CreateClient();

        _scenarioContext.Set(webClient, ScenarioKeys.WebClient);
        _scenarioContext.Set(webClientNoRedirect, ScenarioKeys.WebClientNoRedirect);
        _scenarioContext.Set(apiClient, ScenarioKeys.ApiClient);
        _scenarioContext.Set(string.Empty, ScenarioKeys.LastHtml);
        _scenarioContext.Set((HttpResponseMessage?)null, ScenarioKeys.LastResponse);
        _scenarioContext.Set((string?)null, ScenarioKeys.ApiToken);
        _scenarioContext.Set((string?)null, ScenarioKeys.LastApiBody);
    }

    [AfterScenario]
    public void AfterScenario()
    {
        if (_scenarioContext.TryGetValue(ScenarioKeys.WebClient, out HttpClient? webClient))
        {
            webClient?.Dispose();
        }

        if (_scenarioContext.TryGetValue(ScenarioKeys.WebClientNoRedirect, out HttpClient? webClientNoRedirect))
        {
            webClientNoRedirect?.Dispose();
        }

        if (_scenarioContext.TryGetValue(ScenarioKeys.ApiClient, out HttpClient? apiClient))
        {
            apiClient?.Dispose();
        }
    }
}

public static class ScenarioKeys
{
    public const string WebClient = nameof(WebClient);
    public const string WebClientNoRedirect = nameof(WebClientNoRedirect);
    public const string ApiClient = nameof(ApiClient);
    public const string LastHtml = nameof(LastHtml);
    public const string LastResponse = nameof(LastResponse);
    public const string ApiToken = nameof(ApiToken);
    public const string LastApiBody = nameof(LastApiBody);
    public const string BasketItemId = nameof(BasketItemId);
}

public static class ScenarioContextExtensions
{
    public static HttpClient WebClient(this ScenarioContext ctx) => ctx.Get<HttpClient>(ScenarioKeys.WebClient);
    public static HttpClient WebClientNoRedirect(this ScenarioContext ctx) => ctx.Get<HttpClient>(ScenarioKeys.WebClientNoRedirect);
    public static HttpClient ApiClient(this ScenarioContext ctx) => ctx.Get<HttpClient>(ScenarioKeys.ApiClient);

    public static string LastHtml(this ScenarioContext ctx) => ctx.Get<string>(ScenarioKeys.LastHtml);

    public static void SetLastHtml(this ScenarioContext ctx, string html) =>
        ctx.Set(html, ScenarioKeys.LastHtml);

    public static void SetLastResponse(this ScenarioContext ctx, HttpResponseMessage response) =>
        ctx.Set(response, ScenarioKeys.LastResponse);

    public static HttpResponseMessage LastResponse(this ScenarioContext ctx) =>
        ctx.Get<HttpResponseMessage>(ScenarioKeys.LastResponse);

    public static void SetApiToken(this ScenarioContext ctx, string? token) =>
        ctx.Set(token, ScenarioKeys.ApiToken);

    public static string? ApiToken(this ScenarioContext ctx) =>
        ctx.Get<string?>(ScenarioKeys.ApiToken);

    public static void SetLastApiBody(this ScenarioContext ctx, string body) =>
        ctx.Set(body, ScenarioKeys.LastApiBody);

    public static string LastApiBody(this ScenarioContext ctx) =>
        ctx.Get<string>(ScenarioKeys.LastApiBody);
}
