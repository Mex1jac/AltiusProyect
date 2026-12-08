using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.HttpsPolicy;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Altius.Tests.Integration;

public sealed class HttpsRedirectionTests
{
    private const int HttpsPort = 7443;

    [Fact]
    public async Task ProductionWithoutFlag_RedirectsHttpRequests()
    {
        await using var factory = new ProductionApiFactory(httpsRedirectionEnabled: true);
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        var response = await client.GetAsync("/api/quotes");

        Assert.Equal(HttpStatusCode.TemporaryRedirect, response.StatusCode);
        Assert.StartsWith("https://", response.Headers.Location?.ToString());
    }

    [Fact]
    public async Task ProductionWithFlagDisabled_DoesNotRedirect()
    {
        await using var factory = new ProductionApiFactory(httpsRedirectionEnabled: false);
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        var response = await client.GetAsync("/api/quotes");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private sealed class ProductionApiFactory(bool httpsRedirectionEnabled) : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Production");
            builder.ConfigureServices(services =>
                services.Configure<HttpsRedirectionOptions>(options => options.HttpsPort = HttpsPort));
            builder.ConfigureAppConfiguration((_, configuration) =>
                configuration.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["AdminApiKey"] = "test-admin-key",
                    ["HttpsRedirection:Enabled"] = httpsRedirectionEnabled.ToString()
                }));
        }
    }
}

