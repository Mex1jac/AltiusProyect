using System.Text.Json;
using Altius.Api.Domain.Quotes;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Altius.Tests.Integration;

public sealed class JsonSerializationTests : IClassFixture<JsonSerializationTests.ApiFactory>
{
    private readonly ApiFactory _factory;

    public JsonSerializationTests(ApiFactory factory)
    {
        _factory = factory;
    }

    [Theory]
    [InlineData(QuoteStatus.Draft, "\"draft\"")]
    [InlineData(QuoteStatus.Sent, "\"sent\"")]
    [InlineData(QuoteStatus.Accepted, "\"accepted\"")]
    [InlineData(QuoteStatus.Superseded, "\"superseded\"")]
    public void QuoteStatus_SerializesAsCamelCaseString(QuoteStatus status, string expected)
    {
        using var scope = _factory.Services.CreateScope();
        var options = scope.ServiceProvider
            .GetRequiredService<IOptions<JsonOptions>>()
            .Value;

        var json = JsonSerializer.Serialize(status, options.JsonSerializerOptions);

        Assert.Equal(expected, json);
    }

    [Theory]
    [InlineData("\"draft\"", QuoteStatus.Draft)]
    [InlineData("\"Sent\"", QuoteStatus.Sent)]
    [InlineData("2", QuoteStatus.Accepted)]
    public void QuoteStatus_DeserializesFromStringOrNumber(string json, QuoteStatus expected)
    {
        using var scope = _factory.Services.CreateScope();
        var options = scope.ServiceProvider
            .GetRequiredService<IOptions<JsonOptions>>()
            .Value;

        var status = JsonSerializer.Deserialize<QuoteStatus>(json, options.JsonSerializerOptions);

        Assert.Equal(expected, status);
    }

    public sealed class ApiFactory : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");
        }
    }
}
