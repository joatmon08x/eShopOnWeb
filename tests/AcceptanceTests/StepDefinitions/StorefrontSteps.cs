using System.Net;
using Microsoft.eShopWeb.AcceptanceTests.Support;
using Reqnroll;
using Xunit;

namespace Microsoft.eShopWeb.AcceptanceTests.StepDefinitions;

[Binding]
public sealed class StorefrontSteps
{
    private readonly ScenarioContext _ctx;

    public StorefrontSteps(ScenarioContext ctx)
    {
        _ctx = ctx;
    }

    [Given(@"the storefront is available")]
    public async Task GivenTheStorefrontIsAvailable()
    {
        var response = await _ctx.WebClient().GetAsync("/");
        response.EnsureSuccessStatusCode();
        var html = await response.Content.ReadAsStringAsync();
        _ctx.SetLastResponse(response);
        _ctx.SetLastHtml(html);
    }

    [When(@"I open the home page")]
    public async Task WhenIOpenTheHomePage()
    {
        var response = await _ctx.WebClient().GetAsync("/");
        response.EnsureSuccessStatusCode();
        var html = await response.Content.ReadAsStringAsync();
        _ctx.SetLastResponse(response);
        _ctx.SetLastHtml(html);
    }

    [When(@"I add catalog item (\d+) named ""([^""]*)"" to the basket")]
    public async Task WhenIAddCatalogItemNamedToTheBasket(int id, string name)
    {
        await AddToBasketAsync(id, name, price: null);
    }

    [When(@"I add catalog item (\d+) named ""([^""]*)"" priced ""([^""]*)"" to the basket")]
    public async Task WhenIAddCatalogItemNamedPricedToTheBasket(int id, string name, string price)
    {
        await AddToBasketAsync(id, name, price);
    }

    [When(@"I update the first basket line quantity to (\d+)")]
    public async Task WhenIUpdateTheFirstBasketLineQuantityTo(int quantity)
    {
        var html = _ctx.LastHtml();
        var itemId = HtmlHelpers.GetBasketItemId(html);
        _ctx.Set(itemId, ScenarioKeys.BasketItemId);

        var form = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Items[0].Id"] = itemId,
            ["Items[0].Quantity"] = quantity.ToString(),
            [HtmlHelpers.TokenTag] = HtmlHelpers.GetRequestVerificationToken(html)
        });

        var response = await _ctx.WebClient().PostAsync("/basket/update", form);
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadAsStringAsync();
        _ctx.SetLastResponse(response);
        _ctx.SetLastHtml(body);
    }

    [When(@"I attempt to checkout without signing in")]
    public async Task WhenIAttemptToCheckoutWithoutSigningIn()
    {
        var form = new FormUrlEncodedContent(new Dictionary<string, string>());
        var response = await _ctx.WebClient().PostAsync("/Basket/Checkout", form);
        var body = await response.Content.ReadAsStringAsync();
        _ctx.SetLastResponse(response);
        _ctx.SetLastHtml(body);
    }

    [When(@"I sign in as ""([^""]*)"" with password ""([^""]*)""")]
    public async Task WhenISignInAsWithPassword(string email, string password)
    {
        await SignInAsync(email, password, returnUrl: null, followRedirects: true);
    }

    [When(@"I sign in as ""([^""]*)"" with password ""([^""]*)"" without following redirects")]
    public async Task WhenISignInAsWithPasswordWithoutFollowingRedirects(string email, string password)
    {
        await SignInAsync(email, password, returnUrl: null, followRedirects: false);
    }

    [When(@"I sign in as ""([^""]*)"" with password ""([^""]*)"" returning to checkout")]
    public async Task WhenISignInAsWithPasswordReturningToCheckout(string email, string password)
    {
        await SignInAsync(email, password, returnUrl: "/Basket/Checkout", followRedirects: true);
    }

    [When(@"I pay for the basket with quantity (\d+)")]
    public async Task WhenIPayForTheBasketWithQuantity(int quantity)
    {
        var html = _ctx.LastHtml();
        // After login return to checkout, page should have basket lines; fall back to catalog item id 2
        string itemId;
        try
        {
            itemId = HtmlHelpers.GetBasketItemId(html);
        }
        catch (InvalidOperationException)
        {
            itemId = "2";
        }

        var form = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Items[0].Id"] = itemId,
            ["Items[0].Quantity"] = quantity.ToString(),
            [HtmlHelpers.TokenTag] = HtmlHelpers.GetRequestVerificationToken(html)
        });

        var response = await _ctx.WebClient().PostAsync("/basket/checkout", form);
        var body = await response.Content.ReadAsStringAsync();
        _ctx.SetLastResponse(response);
        _ctx.SetLastHtml(body);
    }

    [When(@"I request my orders without following redirects")]
    public async Task WhenIRequestMyOrdersWithoutFollowingRedirects()
    {
        var response = await _ctx.WebClientNoRedirect().GetAsync("/order/my-orders");
        _ctx.SetLastResponse(response);
        _ctx.SetLastHtml(await response.Content.ReadAsStringAsync());
    }

    [Then(@"I should see the product ""([^""]*)""")]
    [Then(@"I should see ""([^""]*)""")]
    public void ThenIShouldSee(string text)
    {
        var html = _ctx.LastHtml();
        var encoded = System.Net.WebUtility.HtmlEncode(text);
        Assert.True(
            html.Contains(text, StringComparison.Ordinal) || html.Contains(encoded, StringComparison.Ordinal),
            $"Expected page to contain '{text}' (or HTML-encoded form).");
    }

    [Then(@"the basket should contain ""([^""]*)""")]
    public void ThenTheBasketShouldContain(string productName)
    {
        ThenIShouldSee(productName);
    }

    [Then(@"the basket page total should include ""([^""]*)""")]
    public void ThenTheBasketPageTotalShouldInclude(string amount)
    {
        Assert.Contains(amount, _ctx.LastHtml());
        Assert.Contains("/basket/update", _ctx.LastResponse().RequestMessage!.RequestUri!.ToString());
    }

    [Then(@"I should be on the identity login page")]
    public void ThenIShouldBeOnTheIdentityLoginPage()
    {
        var uri = _ctx.LastResponse().RequestMessage!.RequestUri!.ToString();
        Assert.Contains("/Identity/Account/Login", uri, StringComparison.OrdinalIgnoreCase);
    }

    [Then(@"I should be signed in successfully")]
    public void ThenIShouldBeSignedInSuccessfully()
    {
        var response = _ctx.LastResponse();
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal(new Uri("/", UriKind.Relative), response.Headers.Location);
    }

    [Then(@"the sign-in should be rejected")]
    public void ThenTheSignInShouldBeRejected()
    {
        var response = _ctx.LastResponse();
        // Identity UI redisplays the login page (200) or redirects back to login — never 302 to home.
        if (response.StatusCode is HttpStatusCode.Redirect or HttpStatusCode.Found or HttpStatusCode.SeeOther)
        {
            var location = response.Headers.Location?.ToString() ?? string.Empty;
            Assert.False(location is "/" or "~/", $"Unexpected successful redirect to '{location}'");
            Assert.Contains("Login", location, StringComparison.OrdinalIgnoreCase);
        }
        else
        {
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var html = _ctx.LastHtml();
            Assert.Contains("login", html, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Then(@"I should see the order success page")]
    public void ThenIShouldSeeTheOrderSuccessPage()
    {
        var uri = _ctx.LastResponse().RequestMessage!.RequestUri!.ToString();
        Assert.Contains("/Basket/Success", uri, StringComparison.OrdinalIgnoreCase);
    }

    [Then(@"I should be redirected to the account login")]
    public void ThenIShouldBeRedirectedToTheAccountLogin()
    {
        var response = _ctx.LastResponse();
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        var location = response.Headers.Location!.OriginalString;
        Assert.Contains("/Account/Login", location);
    }

    private async Task AddToBasketAsync(int id, string name, string? price)
    {
        var html = _ctx.LastHtml();
        var fields = new Dictionary<string, string>
        {
            ["id"] = id.ToString(),
            ["name"] = name,
            [HtmlHelpers.TokenTag] = HtmlHelpers.GetRequestVerificationToken(html)
        };
        if (price is not null)
        {
            fields["price"] = price;
        }

        var response = await _ctx.WebClient().PostAsync("/basket/index", new FormUrlEncodedContent(fields));
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadAsStringAsync();
        _ctx.SetLastResponse(response);
        _ctx.SetLastHtml(body);
    }

    private async Task SignInAsync(string email, string password, string? returnUrl, bool followRedirects)
    {
        var client = followRedirects ? _ctx.WebClient() : _ctx.WebClientNoRedirect();
        var loginGet = await client.GetAsync("/Identity/Account/Login");
        loginGet.EnsureSuccessStatusCode();
        var loginHtml = await loginGet.Content.ReadAsStringAsync();

        var form = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Email"] = email,
            ["Password"] = password,
            [HtmlHelpers.TokenTag] = HtmlHelpers.GetRequestVerificationToken(loginHtml)
        });

        var path = returnUrl is null
            ? "/Identity/Account/Login"
            : $"/Identity/Account/Login?ReturnUrl={Uri.EscapeDataString(returnUrl)}";

        // Checkout flow historically posts lowercase email/password; both work with model binding.
        if (returnUrl is not null)
        {
            form = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["email"] = email,
                ["password"] = password,
                [HtmlHelpers.TokenTag] = HtmlHelpers.GetRequestVerificationToken(loginHtml)
            });
        }

        var response = await client.PostAsync(path, form);
        var body = await response.Content.ReadAsStringAsync();
        _ctx.SetLastResponse(response);
        _ctx.SetLastHtml(body);
    }
}
