using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using LabDotnetTesting.Api;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace LabDotnetTesting.Tests;

public sealed class OrderEndpointTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task MissingCustomerIs400()
    {
        HttpResponseMessage response = await _client.PostAsJsonAsync("/orders", new { amount = 100 });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task PricedOrder()
    {
        HttpResponseMessage response = await _client.PostAsJsonAsync("/orders", new { customer = "Ada", amount = 100 });
        _ = response.EnsureSuccessStatusCode();
        using JsonDocument document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());

        Assert.Equal(90m, document.RootElement.GetProperty("total").GetDecimal());
    }

    [Fact]
    public async Task MissingClock()
    {
        await using MissingClockApiFactory missing = new();
        HttpClient client = missing.CreateClient();

        HttpResponseMessage response = await client.PostAsJsonAsync("/orders", new { customer = "Ada", amount = 100 });

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
    }

    [Fact]
    public async Task ClockReplacedAfterNoon()
    {
        await using WebApplicationFactory<Program> afternoon = factory.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<IClock>();
                _ = services.AddSingleton<IClock>(new FixedClock(new DateTimeOffset(2026, 6, 1, 13, 0, 0, TimeSpan.Zero)));
            }));
        HttpClient client = afternoon.CreateClient();

        HttpResponseMessage response = await client.PostAsJsonAsync("/orders", new { customer = "Ada", amount = 100 });
        _ = response.EnsureSuccessStatusCode();
        using JsonDocument document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());

        Assert.Equal(100m, document.RootElement.GetProperty("total").GetDecimal());
    }

    [Fact]
    public async Task MissingClockIsProblemDetails()
    {
        await using MissingClockApiFactory missing = new();
        HttpClient client = missing.CreateClient();

        HttpResponseMessage response = await client.PostAsJsonAsync("/orders", new { customer = "Ada", amount = 100 });
        string body = await response.Content.ReadAsStringAsync();
        using JsonDocument document = JsonDocument.Parse(body);

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal(500, document.RootElement.GetProperty("status").GetInt32());
        Assert.False(document.RootElement.TryGetProperty("exception", out _));
        Assert.DoesNotContain("InvalidOperationException", body);
        Assert.DoesNotContain("   at ", body);
    }

    [Fact]
    public async Task MissingClockIsProblemDetailsInProduction()
    {
        await using MissingClockApiFactory missing = new();
        await using WebApplicationFactory<Program> production = missing.WithWebHostBuilder(builder =>
            builder.UseEnvironment("Production"));
        HttpClient client = production.CreateClient();

        HttpResponseMessage response = await client.PostAsJsonAsync("/orders", new { customer = "Ada", amount = 100 });

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        using JsonDocument document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(500, document.RootElement.GetProperty("status").GetInt32());
        Assert.False(document.RootElement.TryGetProperty("exception", out _));
    }

    [Fact]
    public async Task Swagger_ui_is_available_in_development()
    {
        HttpResponseMessage response = await _client.GetAsync("/swagger/index.html");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
