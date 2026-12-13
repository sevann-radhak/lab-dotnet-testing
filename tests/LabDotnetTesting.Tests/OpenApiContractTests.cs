using System.Text.Json;

namespace LabDotnetTesting.Tests;

public sealed class OpenApiContractTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task PostOrdersDeclares200And400()
    {
        using JsonDocument document = await ReadDocument();
        JsonElement responses = PostOrders(document).GetProperty("responses");

        Assert.True(responses.TryGetProperty("200", out _));
        Assert.True(responses.TryGetProperty("400", out _));
    }

    [Fact]
    public async Task OrderRequestSchemaHasCustomerAndAmount()
    {
        using JsonDocument document = await ReadDocument();
        JsonElement schema = PostOrders(document)
            .GetProperty("requestBody").GetProperty("content").GetProperty("application/json").GetProperty("schema");
        JsonElement request = Resolve(document, FindReference(schema));
        JsonElement properties = request.GetProperty("properties");
        string[] required = [.. request.GetProperty("required").EnumerateArray().Select(item => item.GetString()!)];

        Assert.True(properties.TryGetProperty("customer", out _));
        Assert.True(properties.TryGetProperty("amount", out _));
        Assert.Contains("customer", required);
        Assert.Contains("amount", required);
    }

    private async Task<JsonDocument> ReadDocument()
    {
        HttpResponseMessage response = await _client.GetAsync("/openapi/v1.json");
        _ = response.EnsureSuccessStatusCode();
        return JsonDocument.Parse(await response.Content.ReadAsStringAsync());
    }

    private static JsonElement PostOrders(JsonDocument document)
    {
        return document.RootElement.GetProperty("paths").GetProperty("/orders").GetProperty("post");
    }

    // The request is nullable, so .NET 10 writes oneOf [null, $ref]. Find the $ref wherever it sits.
    private static string FindReference(JsonElement schema)
    {
        if (schema.TryGetProperty("$ref", out JsonElement reference))
        {
            return reference.GetString()!;
        }

        return schema.GetProperty("oneOf").EnumerateArray()
            .Single(item => item.TryGetProperty("$ref", out _))
            .GetProperty("$ref").GetString()!;
    }

    private static JsonElement Resolve(JsonDocument document, string reference)
    {
        string name = reference["#/components/schemas/".Length..];
        return document.RootElement.GetProperty("components").GetProperty("schemas").GetProperty(name);
    }
}
