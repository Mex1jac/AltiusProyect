using Altius.Api.Application.Catalog;
using Altius.Api.Application.ElevatorConfiguration;
using Altius.Api.Application.Quotes;
using Altius.Api.Controllers;
using Altius.Api.Infrastructure.Data;
using Altius.Api.Infrastructure.Pdf;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddControllers()
    .AddJsonOptions(options =>
        options.JsonSerializerOptions.Converters.Add(
            new JsonStringEnumConverter(JsonNamingPolicy.CamelCase)));
builder.Services.AddScoped<MySqlConnectionFactory>();
builder.Services.AddScoped<ICatalogRepository, MySqlCatalogRepository>();
builder.Services.AddScoped<IQuoteRepository, MySqlQuoteRepository>();
builder.Services.AddScoped<IElevatorConfigurationRepository, MySqlElevatorConfigurationRepository>();
builder.Services.AddSingleton<IQuotePdfGenerator, QuotePdfGenerator>();
builder.Services.AddScoped<CatalogService>();
builder.Services.AddScoped<QuoteService>();
builder.Services.AddScoped<ElevatorConfigurationService>();
builder.Services.AddScoped<AdminApiKeyFilter>();
builder.Services.AddRateLimiter(options =>
{
	options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
	options.AddPolicy<string>("publicQuoteRequests", context =>
		RateLimitPartition.GetFixedWindowLimiter(
			context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
			_ => new FixedWindowRateLimiterOptions
			{
				AutoReplenishment = true,
				PermitLimit = 5,
				QueueLimit = 0,
				Window = TimeSpan.FromMinutes(1)
			}));
});

builder.Services.AddCors(options => options.AddPolicy("Frontend", policy =>
	policy.WithOrigins(builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [])
		.AllowAnyHeader()
		.AllowAnyMethod()
		.WithExposedHeaders("Content-Disposition")));

var app = builder.Build();

if (!app.Environment.IsDevelopment() &&
	builder.Configuration.GetValue("HttpsRedirection:Enabled", true))
{
	app.UseHttpsRedirection();
}

app.UseRouting();
app.UseCors("Frontend");
app.UseRateLimiter();
app.MapControllers();

app.Run();

public partial class Program;
