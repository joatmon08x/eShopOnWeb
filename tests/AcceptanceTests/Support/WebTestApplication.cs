using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.eShopWeb.Infrastructure.Data;
using Microsoft.eShopWeb.Infrastructure.Identity;
using Microsoft.eShopWeb.Web.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Microsoft.eShopWeb.AcceptanceTests.Support;

/// <summary>
/// Hosts the MVC storefront with in-memory EF (same approach as FunctionalTests).
/// </summary>
public sealed class WebTestApplication : WebApplicationFactory<IBasketViewModelService>
{
    private readonly string _catalogDbName = $"AcceptanceWebCatalog_{Guid.NewGuid():N}";
    private readonly string _identityDbName = $"AcceptanceWebIdentity_{Guid.NewGuid():N}";

    protected override IHost CreateHost(IHostBuilder builder)
    {
        builder.UseEnvironment("Development");

        builder.ConfigureServices(services =>
        {
            var descriptors = services.Where(d =>
                    d.ServiceType == typeof(DbContextOptions<CatalogContext>) ||
                    d.ServiceType == typeof(DbContextOptions<AppIdentityDbContext>))
                .ToList();

            foreach (var descriptor in descriptors)
            {
                services.Remove(descriptor);
            }

            services.AddScoped(_ => new DbContextOptionsBuilder<CatalogContext>()
                .UseInMemoryDatabase(_catalogDbName)
                .Options);

            services.AddScoped(_ => new DbContextOptionsBuilder<AppIdentityDbContext>()
                .UseInMemoryDatabase(_identityDbName)
                .Options);
        });

        return base.CreateHost(builder);
    }
}
