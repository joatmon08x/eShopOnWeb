using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.eShopWeb.AcceptanceTests.Support;
using Microsoft.eShopWeb.PublicApi.AuthEndpoints;
using Microsoft.eShopWeb.PublicApi.CatalogItemEndpoints;
using Reqnroll;
using Xunit;

namespace Microsoft.eShopWeb.AcceptanceTests.StepDefinitions;

[Binding]
public sealed class PublicApiSteps
{
    private readonly ScenarioContext _ctx;
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    public PublicApiSteps(ScenarioContext ctx)
    {
        _ctx = ctx;
    }

    [Given(@"the public API is available")]
    public async Task GivenThePublicApiIsAvailable()
    {
        var response = await _ctx.ApiClient().GetAsync("/api/catalog-items?pageSize=1");
        response.EnsureSuccessStatusCode();
    }

    [When(@"I POST authenticate with username ""([^""]*)"" and password ""([^""]*)""")]
    public async Task WhenIPostAuthenticate(string username, string password)
    {
        var payload = new AuthenticateRequest { Username = username, Password = password };
        var content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");
        var response = await _ctx.ApiClient().PostAsync("api/authenticate", content);
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadAsStringAsync();
        _ctx.SetLastResponse(response);
        _ctx.SetLastApiBody(body);

        var model = JsonSerializer.Deserialize<AuthenticateResponse>(body, JsonOptions);
        _ctx.SetApiToken(model?.Token);
        _ctx.Set(model?.Result ?? false, "AuthenticateResult");
    }

    [When(@"I GET catalog items with page size (\d+)")]
    public async Task WhenIGetCatalogItemsWithPageSize(int pageSize)
    {
        var response = await _ctx.ApiClient().GetAsync($"/api/catalog-items?pageSize={pageSize}");
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadAsStringAsync();
        _ctx.SetLastResponse(response);
        _ctx.SetLastApiBody(body);
    }

    [When(@"I GET catalog items with page size (\d+) using the API token")]
    public async Task WhenIGetCatalogItemsWithPageSizeUsingTheApiToken(int pageSize)
    {
        var client = _ctx.ApiClient();
        var token = _ctx.ApiToken();
        Assert.False(string.IsNullOrWhiteSpace(token));
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        await WhenIGetCatalogItemsWithPageSize(pageSize);
    }

    [When(@"I GET catalog item (\d+)")]
    public async Task WhenIGetCatalogItem(int id)
    {
        var response = await _ctx.ApiClient().GetAsync($"api/catalog-items/{id}");
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadAsStringAsync();
        _ctx.SetLastResponse(response);
        _ctx.SetLastApiBody(body);
    }

    [When(@"I create a catalog item named ""([^""]*)"" as the authenticated API user")]
    public async Task WhenICreateACatalogItemNamedAsTheAuthenticatedApiUser(string name)
    {
        var token = _ctx.ApiToken();
        Assert.False(string.IsNullOrWhiteSpace(token));

        var client = _ctx.ApiClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var request = new CreateCatalogItemRequest
        {
            CatalogBrandId = 1,
            CatalogTypeId = 2,
            Description = "bdd characterization item",
            Name = name,
            Price = 1.23m
        };
        var content = new StringContent(JsonSerializer.Serialize(request), Encoding.UTF8, "application/json");
        var response = await client.PostAsync("api/catalog-items", content);
        var body = await response.Content.ReadAsStringAsync();
        _ctx.SetLastResponse(response);
        _ctx.SetLastApiBody(body);
    }

    [Then(@"the authenticate result should be true")]
    public void ThenTheAuthenticateResultShouldBeTrue()
    {
        Assert.True(_ctx.Get<bool>("AuthenticateResult"));
    }

    [Then(@"the authenticate result should be false")]
    public void ThenTheAuthenticateResultShouldBeFalse()
    {
        Assert.False(_ctx.Get<bool>("AuthenticateResult"));
    }

    [Then(@"I should receive an API token")]
    public void ThenIShouldReceiveAnApiToken()
    {
        Assert.False(string.IsNullOrWhiteSpace(_ctx.ApiToken()));
    }

    [Then(@"the catalog response should include at least (\d+) item")]
    public void ThenTheCatalogResponseShouldIncludeAtLeastItem(int count)
    {
        using var doc = JsonDocument.Parse(_ctx.LastApiBody());
        var root = doc.RootElement;
        JsonElement catalogItems;
        if (root.TryGetProperty("catalogItems", out catalogItems) ||
            root.TryGetProperty("CatalogItems", out catalogItems))
        {
            Assert.True(catalogItems.GetArrayLength() >= count);
            return;
        }

        // Some list endpoints wrap differently; fall back to searching for array-like content.
        Assert.True(_ctx.LastApiBody().Contains("catalogItems", StringComparison.OrdinalIgnoreCase));
    }

    [Then(@"the catalog response should include an item named ""([^""]*)""")]
    public void ThenTheCatalogResponseShouldIncludeAnItemNamed(string name)
    {
        Assert.Contains(name, _ctx.LastApiBody(), StringComparison.Ordinal);
    }

    [Then(@"the catalog item name should be ""([^""]*)""")]
    public void ThenTheCatalogItemNameShouldBe(string name)
    {
        using var doc = JsonDocument.Parse(_ctx.LastApiBody());
        var root = doc.RootElement;
        if (root.TryGetProperty("catalogItem", out var item) ||
            root.TryGetProperty("CatalogItem", out item))
        {
            var actual = item.TryGetProperty("name", out var n) ? n.GetString()
                : item.GetProperty("Name").GetString();
            Assert.Equal(name, actual);
            return;
        }

        Assert.Contains(name, _ctx.LastApiBody(), StringComparison.Ordinal);
    }

    [Then(@"the API response status should be (\d+)")]
    public void ThenTheApiResponseStatusShouldBe(int statusCode)
    {
        Assert.Equal((HttpStatusCode)statusCode, _ctx.LastResponse().StatusCode);
    }

    [Then(@"the API response should succeed")]
    public void ThenTheApiResponseShouldSucceed()
    {
        _ctx.LastResponse().EnsureSuccessStatusCode();
    }

    [Then(@"the created catalog item name should be ""([^""]*)""")]
    public void ThenTheCreatedCatalogItemNameShouldBe(string name)
    {
        ThenTheCatalogItemNameShouldBe(name);
    }
}
