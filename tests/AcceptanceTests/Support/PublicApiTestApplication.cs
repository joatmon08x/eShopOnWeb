using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

namespace Microsoft.eShopWeb.AcceptanceTests.Support;

/// <summary>
/// Hosts PublicApi with UseOnlyInMemoryDatabase forced via configuration
/// (mirrors PublicApiIntegrationTests + appsettings.test.json).
/// </summary>
public sealed class PublicApiTestApplication : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(Microsoft.AspNetCore.Hosting.IWebHostBuilder builder)
    {
        builder.ConfigureAppConfiguration((_, config) =>
        {
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["UseOnlyInMemoryDatabase"] = "true"
            });
        });
    }
}
