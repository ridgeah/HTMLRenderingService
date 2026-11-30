using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

namespace Progressive.HtmlRendering.API.Tests;

public sealed class ApiFactory : WebApplicationFactory<Program>
{
    public const string ApiKey = "integration-test-key";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ApiKeyAuthentication:Enabled"] = "true",
            ["ApiKeyAuthentication:Keys:0"] = ApiKey
        }));
    }
}

public sealed class HtmlApiIntegrationTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private const string ExamplePayload = """
    {
      "title": "First Off Fail",
      "subtitle": "Daily Action Summary",
      "showDate": true,
      "showFooter": true,
      "components": [
        { "type": "text", "text": "The following is an overview of outstanding First Off Fail tickets." },
        { "type": "kpi", "items": [ { "label": "Open", "value": 12, "color": "primary" }, { "label": "New (24h)", "value": 4, "color": "info" }, { "label": "Closed (24h)", "value": 8, "color": "success" } ] },
        { "type": "heading", "text": "Business Unit Overview", "color": "black" },
        {
          "type": "grid", "striped": true, "showHeader": true, "emptyMessage": "No records available.",
          "columns": [ { "field": "businessUnit", "title": "Business Unit", "align": "left", "bold": true }, { "field": "open", "title": "Open Tickets", "align": "right" }, { "field": "closed", "title": "Closed Tickets", "align": "right" } ],
          "rows": [ { "businessUnit": "BU1", "open": 5, "closed": 3 }, { "businessUnit": "BU2", "open": 2, "closed": 6 }, { "businessUnit": "BU3", "open": 5, "closed": 2 } ]
        },
        { "type": "callout", "title": "Action Required", "text": "Please review all outstanding First Off Fail tickets.", "color": "warning" },
        { "type": "button", "text": "Open Dashboard", "url": "https://example.com/dashboard", "color": "primary" }
      ]
    }
    """;

    private HttpClient CreateClient(bool withKey = true)
    {
        var client = factory.CreateClient();
        if (withKey)
        {
            client.DefaultRequestHeaders.Add("X-API-Key", ApiFactory.ApiKey);
        }

        return client;
    }

    private static StringContent Json(string json) => new(json, Encoding.UTF8, "application/json");

    [Fact]
    public async Task Render_ValidRequest_ReturnsHtmlString()
    {
        var response = await CreateClient().PostAsync("/api/html/render", Json(ExamplePayload));
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/html", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal("utf-8", response.Content.Headers.ContentType?.CharSet);
        Assert.StartsWith("<!DOCTYPE html", body);
        Assert.Contains("Business Unit Overview", body);
    }

    [Theory]
    [InlineData("{ not json")]
    [InlineData("""{ "components": "should be an array" }""")]
    [InlineData("""{ "showDate": "yes", "components": [] }""")]
    public async Task Render_MalformedPayload_Returns400ProblemDetails(string payload)
    {
        var response = await CreateClient().PostAsync("/api/html/render", Json(payload));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Render_EmptyBody_Returns400()
    {
        var response = await CreateClient().PostAsync("/api/html/render", Json(string.Empty));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Render_InvalidComponents_Returns400WithDescriptiveErrors()
    {
        var response = await CreateClient().PostAsync("/api/html/render", Json("""
        { "components": [ { "type": "chart" }, { "type": "button", "text": "x", "url": "javascript:alert(1)" } ] }
        """));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var errors = document.RootElement.GetProperty("errors");
        Assert.True(errors.TryGetProperty("components[0].type", out _));
        Assert.True(errors.TryGetProperty("components[1].url", out _));
    }

    [Fact]
    public async Task Render_WrongContentType_Returns415()
    {
        var content = new StringContent(ExamplePayload, Encoding.UTF8, "text/plain");
        var response = await CreateClient().PostAsync("/api/html/render", content);

        Assert.Equal(HttpStatusCode.UnsupportedMediaType, response.StatusCode);
    }

    [Fact]
    public async Task Render_WithoutApiKey_Returns401()
    {
        var response = await CreateClient(withKey: false).PostAsync("/api/html/render", Json(ExamplePayload));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Render_WithWrongApiKey_Returns401()
    {
        var client = CreateClient(withKey: false);
        client.DefaultRequestHeaders.Add("X-API-Key", "wrong-key");

        var response = await client.PostAsync("/api/html/render", Json(ExamplePayload));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Health_IsAvailableWithoutApiKey()
    {
        var response = await CreateClient(withKey: false).GetAsync("/api/health");
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", document.RootElement.GetProperty("status").GetString());
    }

    [Fact]
    public async Task Components_ReturnsSupportedComponentTypes()
    {
        var response = await CreateClient().GetAsync("/api/html/components");
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var types = document.RootElement.EnumerateArray().Select(e => e.GetProperty("type").GetString()).ToList();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("grid", types);
        Assert.Contains("kpi", types);
        Assert.All(document.RootElement.EnumerateArray(), e => Assert.False(string.IsNullOrWhiteSpace(e.GetProperty("description").GetString())));
    }

    [Fact]
    public async Task Styles_ReturnsCorporateColourTokens()
    {
        var response = await CreateClient().GetAsync("/api/html/styles");
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var tokens = document.RootElement.EnumerateArray().ToDictionary(e => e.GetProperty("token").GetString()!, e => e.GetProperty("background").GetString());

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(["primary", "black", "danger", "info", "warning", "success", "neutral"], tokens.Keys);
        Assert.Equal("#CB0044", tokens["danger"]);
    }
}
