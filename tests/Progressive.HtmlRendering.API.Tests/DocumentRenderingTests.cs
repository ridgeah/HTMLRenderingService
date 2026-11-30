using Progressive.HtmlRendering.API.Helpers;

namespace Progressive.HtmlRendering.API.Tests;

public sealed class DocumentRenderingTests
{
    [Fact]
    public async Task Document_IsCompleteEmailCompatibleHtml()
    {
        var html = await TestServices.RenderAsync("""{ "title": "Report", "components": [ { "type": "text", "text": "Hello" } ] }""");

        Assert.StartsWith("<!DOCTYPE html", html);
        Assert.Contains("<!--[if mso]>", html);
        Assert.Contains("<title>Report</title>", html);
        Assert.DoesNotContain("<script", html, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("display:flex", html);
        Assert.DoesNotContain("display:grid", html);
        Assert.DoesNotContain("<link", html);
        Assert.EndsWith("</html>", html);
    }

    [Fact]
    public async Task Header_IsAddedFromRequestTitleSubtitleAndDate()
    {
        var html = await TestServices.RenderAsync("""{ "title": "First Off Fail", "subtitle": "Daily Action Summary", "showDate": true, "components": [] }""");

        Assert.Contains(">First Off Fail</div>", html);
        Assert.Contains(">Daily Action Summary</div>", html);
        Assert.Contains("Report date: 15/01/2026 09:30", html);
        Assert.Contains("bgcolor=\"#37424A\"", html);
    }

    [Fact]
    public async Task Footer_IsIncludedOrExcluded()
    {
        var withFooter = await TestServices.RenderAsync("""{ "showFooter": true, "components": [] }""");
        var withoutFooter = await TestServices.RenderAsync("""{ "showFooter": false, "components": [] }""");

        Assert.Contains("Progressive Technology", withFooter);
        Assert.Contains("automated notification", withFooter);
        Assert.DoesNotContain("Progressive Technology", withoutFooter);
    }

    [Fact]
    public async Task Footer_ShowsGenerationDate_WhenNoHeaderIsPresent()
    {
        var html = await TestServices.RenderAsync("""{ "showDate": true, "components": [] }""");

        Assert.Contains("Generated: 15/01/2026 09:30", html);
    }

    [Fact]
    public async Task MultipleHeadings_RenderWithBlackBackgroundByDefault()
    {
        var html = await TestServices.RenderAsync("""
        {
          "components": [
            { "type": "heading", "text": "Section One" },
            { "type": "heading", "text": "Section Two" },
            { "type": "heading", "text": "Section Three", "color": "danger" }
          ]
        }
        """);

        Assert.Equal(2, TestServices.CountOccurrences(html, "bgcolor=\"#000000\" style=\"background-color:#000000;color:#FFFFFF;"));
        Assert.Contains("bgcolor=\"#CB0044\"", html);
        Assert.Contains(">Section One</td>", html);
        Assert.Contains(">Section Two</td>", html);
        Assert.Contains(">Section Three</td>", html);
    }

    [Fact]
    public async Task MultipleKpiSections_RenderWithAutomaticWidths()
    {
        var html = await TestServices.RenderAsync("""
        {
          "components": [
            { "type": "kpi", "items": [ { "label": "Open", "value": 12, "color": "primary" }, { "label": "New", "value": 4, "color": "info" }, { "label": "Closed", "value": 8, "color": "success" } ] },
            { "type": "kpi", "items": [ { "label": "Rate", "value": 0.25, "format": "P0", "color": "warning" }, { "label": "Pending", "value": null } ] }
          ]
        }
        """);

        Assert.Equal(3, TestServices.CountOccurrences(html, "width=\"33%\""));
        Assert.Equal(2, TestServices.CountOccurrences(html, "width=\"50%\""));
        Assert.Contains(">12</div>", html);
        Assert.Contains(">25%</div>", html);
        Assert.Contains(">-</div>", html);
        Assert.Contains("bgcolor=\"#278653\"", html);
    }

    [Fact]
    public async Task Components_AreRenderedInSuppliedOrder()
    {
        var html = await TestServices.RenderAsync("""
        {
          "title": "Order Test",
          "components": [
            { "type": "callout", "text": "MARKER-1", "color": "info" },
            { "type": "text", "text": "MARKER-2" },
            { "type": "divider" },
            { "type": "heading", "text": "MARKER-3" },
            { "type": "spacer", "height": 30 },
            { "type": "grid", "columns": [ { "field": "a" } ], "rows": [ { "a": "MARKER-4" } ] },
            { "type": "button", "text": "MARKER-5", "url": "https://example.com" },
            { "type": "text", "text": "MARKER-6" }
          ]
        }
        """);

        var positions = Enumerable.Range(1, 6).Select(i => html.IndexOf($"MARKER-{i}", StringComparison.Ordinal)).ToList();
        Assert.All(positions, p => Assert.True(p >= 0));
        Assert.Equal(positions.Order().ToList(), positions);
        Assert.True(html.IndexOf("Order Test</div>", StringComparison.Ordinal) < positions[0]);
        Assert.True(html.IndexOf("Progressive Technology", StringComparison.Ordinal) > positions[^1]);
    }

    [Fact]
    public async Task TextComponent_SupportsAlignmentAndBold()
    {
        var html = await TestServices.RenderAsync("""{ "components": [ { "type": "text", "text": "Centred", "align": "centre", "bold": true } ] }""");

        Assert.Contains("text-align:center;font-weight:bold", html);
    }

    [Fact]
    public async Task Button_RendersValidatedHyperlink()
    {
        var html = await TestServices.RenderAsync("""{ "components": [ { "type": "button", "text": "Open Dashboard", "url": "https://example.com/dashboard?a=1&b=2", "color": "primary" } ] }""");

        Assert.Contains("href=\"https://example.com/dashboard?a=1&amp;b=2\"", html);
        Assert.Contains(">Open Dashboard</a>", html);
    }

    [Fact]
    public async Task Spacer_RendersConfiguredHeight()
    {
        var html = await TestServices.RenderAsync("""{ "components": [ { "type": "spacer", "height": 42 } ] }""");

        Assert.Contains("height=\"42\"", html);
    }

    [Fact]
    public async Task HtmlInjection_IsEncodedEverywhere()
    {
        var html = await TestServices.RenderAsync("""
        {
          "title": "<script>alert('title')</script>",
          "subtitle": "<b>sub</b>",
          "components": [
            { "type": "text", "text": "<img src=x onerror=alert(1)>" },
            { "type": "heading", "text": "<iframe src='evil'></iframe>" },
            { "type": "kpi", "items": [ { "label": "<svg onload=alert(1)>", "value": "<script>v</script>" } ] },
            { "type": "callout", "title": "<script>t</script>", "text": "\" onmouseover=\"alert(1)", "color": "danger" },
            { "type": "grid", "columns": [ { "field": "x", "title": "<script>col</script>" } ], "rows": [ { "x": "<script>cell</script>" } ] },
            { "type": "button", "text": "<script>btn</script>", "url": "https://example.com/\"><script>" }
          ]
        }
        """);

        Assert.DoesNotContain("<script", html, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("<img", html, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("<iframe", html, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("<svg", html, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("<b>sub", html);
        Assert.DoesNotContain("\" onmouseover=\"", html);
        Assert.Contains("&lt;script&gt;cell&lt;/script&gt;", html);
    }

    [Theory]
    [InlineData("primary", "#37424A", "#FFFFFF")]
    [InlineData("black", "#000000", "#FFFFFF")]
    [InlineData("danger", "#CB0044", "#FFFFFF")]
    [InlineData("info", "#00A9E0", "#FFFFFF")]
    [InlineData("warning", "#F0AB00", "#000000")]
    [InlineData("success", "#278653", "#FFFFFF")]
    [InlineData("neutral", "#F4F6F7", "#37424A")]
    [InlineData("DANGER", "#CB0044", "#FFFFFF")]
    public void CorporateColourTokens_ResolveToPalette(string token, string background, string foreground)
    {
        var colours = TestServices.CreateColourHelper();

        Assert.True(colours.IsValidToken(token));
        var resolved = colours.Resolve(token, ColourHelper.Primary);
        Assert.Equal(background, resolved.Background);
        Assert.Equal(foreground, resolved.Foreground);
    }

    [Theory]
    [InlineData("red")]
    [InlineData("#FF0000")]
    [InlineData("primary;background:url(x)")]
    [InlineData("")]
    public void InvalidColourTokens_AreRejected(string token)
    {
        var colours = TestServices.CreateColourHelper();

        Assert.False(colours.IsValidToken(token));
        Assert.Equal("#37424A", colours.Resolve(token, ColourHelper.Primary).Background);
    }

    [Fact]
    public void SupportedComponents_IncludeAllBuiltInTypes()
    {
        var types = TestServices.CreateService().GetSupportedComponents().Select(c => c.Type).ToList();

        Assert.Equal(["button", "callout", "divider", "footer", "grid", "header", "heading", "kpi", "spacer", "text"], types);
    }
}
