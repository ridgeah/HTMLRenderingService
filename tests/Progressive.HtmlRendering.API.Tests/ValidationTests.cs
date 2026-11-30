namespace Progressive.HtmlRendering.API.Tests;

public sealed class ValidationTests
{
    [Theory]
    [InlineData("chart")]
    [InlineData("script")]
    [InlineData("<b>")]
    public void InvalidComponentType_ReturnsError(string type)
    {
        var errors = TestServices.Validate($$"""{ "components": [ { "type": "{{type}}" } ] }""");

        Assert.Contains("components[0].type", errors.Keys);
        Assert.Contains("Unsupported component type", errors["components[0].type"][0]);
    }

    [Fact]
    public void MissingComponentType_ReturnsError()
    {
        var errors = TestServices.Validate("""{ "components": [ { "text": "no type" } ] }""");

        Assert.Contains("components[0].type", errors.Keys);
    }

    [Theory]
    [InlineData("javascript:alert(1)")]
    [InlineData("JAVASCRIPT:alert(1)")]
    [InlineData("data:text/html;base64,PHNjcmlwdD4=")]
    [InlineData("vbscript:msgbox")]
    [InlineData("file:///c:/windows/system.ini")]
    [InlineData("/relative/path")]
    [InlineData("not a url")]
    [InlineData("")]
    public void InvalidButtonUrls_AreRejected(string url)
    {
        var errors = TestServices.Validate($$"""{ "components": [ { "type": "button", "text": "Go", "url": "{{url}}" } ] }""");

        Assert.Contains("components[0].url", errors.Keys);
    }

    [Theory]
    [InlineData("https://example.com")]
    [InlineData("http://intranet/report")]
    [InlineData("mailto:quality@example.com")]
    public void PermittedButtonUrls_AreAccepted(string url)
    {
        var errors = TestServices.Validate($$"""{ "components": [ { "type": "button", "text": "Go", "url": "{{url}}" } ] }""");

        Assert.Empty(errors);
    }

    [Theory]
    [InlineData("""{ "type": "heading" }""", "components[0].text")]
    [InlineData("""{ "type": "heading", "text": "H", "color": "purple" }""", "components[0].color")]
    [InlineData("""{ "type": "text" }""", "components[0].text")]
    [InlineData("""{ "type": "text", "text": "T", "align": "justify" }""", "components[0].align")]
    [InlineData("""{ "type": "callout", "text": "C", "color": "primary" }""", "components[0].color")]
    [InlineData("""{ "type": "callout" }""", "components[0].text")]
    [InlineData("""{ "type": "kpi", "items": [] }""", "components[0].items")]
    [InlineData("""{ "type": "kpi", "items": [ { "value": 1 } ] }""", "components[0].items[0].label")]
    [InlineData("""{ "type": "kpi", "items": [ { "label": "L", "value": 1, "color": "pink" } ] }""", "components[0].items[0].color")]
    [InlineData("""{ "type": "button", "url": "https://example.com" }""", "components[0].text")]
    [InlineData("""{ "type": "spacer", "height": 5000 }""", "components[0].height")]
    [InlineData("""{ "type": "divider", "color": "rainbow" }""", "components[0].color")]
    [InlineData("""{ "type": "heading", "text": 123 }""", "components[0]")]
    [InlineData("""{ "type": "header" }""", "components[0].title")]
    public void MissingOrInvalidComponentProperties_ReturnErrors(string component, string expectedKey)
    {
        var errors = TestServices.Validate($$"""{ "components": [ {{component}} ] }""");

        Assert.Contains(expectedKey, errors.Keys);
    }

    [Fact]
    public void MissingComponentsArray_ReturnsError()
    {
        var errors = TestServices.Validate("""{ "title": "No components" }""");

        Assert.Contains("components", errors.Keys);
    }

    [Fact]
    public void NullComponent_ReturnsError()
    {
        var errors = TestServices.Validate("""{ "components": [ null ] }""");

        Assert.Contains("components[0]", errors.Keys);
    }

    [Fact]
    public void ExceedingComponentLimit_ReturnsError()
    {
        var components = string.Join(",", Enumerable.Repeat("""{ "type": "divider" }""", 101));
        var errors = TestServices.Validate($$"""{ "components": [ {{components}} ] }""");

        Assert.Contains("components", errors.Keys);
    }

    [Fact]
    public void NullRequest_ReturnsError()
    {
        var errors = TestServices.CreateService().Validate(null);

        Assert.Contains("request", errors.Keys);
    }

    [Fact]
    public async Task RenderAsync_WithInvalidRequest_Throws()
    {
        var service = TestServices.CreateService();

        await Assert.ThrowsAsync<Services.HtmlRenderValidationException>(() =>
            service.RenderAsync(TestServices.Parse("""{ "components": [ { "type": "unknown" } ] }""")));
    }
}
