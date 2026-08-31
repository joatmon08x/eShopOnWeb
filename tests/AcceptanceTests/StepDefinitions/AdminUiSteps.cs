using Reqnroll;
using Xunit;

namespace Microsoft.eShopWeb.AcceptanceTests.StepDefinitions;

[Binding]
public sealed class AdminUiSteps
{
    // Placeholder bindings for the @ignore @browser admin UI scenario.
    // Automating Blazor WASM against WebApplicationFactory TestServer is unreliable;
    // run PublicApi admin scenarios instead (see Admin.feature @ci scenario).

    [Given(@"Web and PublicApi are running for admin UI")]
    public void GivenWebAndPublicApiAreRunningForAdminUi()
    {
        Assert.Fail(
            "Admin Blazor WASM UI requires a real browser (Playwright) against running Web (:5001) " +
            "and PublicApi (:5099). Tagged @ignore until a browser harness is added. " +
            "API-side admin coverage runs in the @ci scenario in Admin.feature.");
    }

    [When(@"I open ""([^""]*)"" as ""([^""]*)""")]
    public void WhenIOpenAs(string path, string email)
    {
        Assert.Fail($"Browser step not implemented for {path} as {email}.");
    }

    [Then(@"I should see the admin catalog list")]
    public void ThenIShouldSeeTheAdminCatalogList()
    {
        Assert.Fail("Browser assertion not implemented.");
    }
}
