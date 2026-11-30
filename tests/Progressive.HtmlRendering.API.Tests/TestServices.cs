using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Progressive.HtmlRendering.API.Configuration;
using Progressive.HtmlRendering.API.Helpers;
using Progressive.HtmlRendering.API.Interfaces;
using Progressive.HtmlRendering.API.Models;

namespace Progressive.HtmlRendering.API.Tests;

internal sealed class FixedTimeProvider(DateTimeOffset utcNow) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => utcNow;
}

internal static class TestServices
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public static readonly DateTimeOffset FixedUtcNow = new(2026, 1, 15, 9, 30, 0, TimeSpan.Zero);

    public static ServiceProvider BuildProvider()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Rendering:TimeZoneId"] = "UTC" })
            .Build();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddHtmlRendering(configuration);
        services.AddSingleton<TimeProvider>(new FixedTimeProvider(FixedUtcNow));
        return services.BuildServiceProvider();
    }

    public static IHtmlRenderingService CreateService() => BuildProvider().GetRequiredService<IHtmlRenderingService>();

    public static ColourHelper CreateColourHelper() => BuildProvider().GetRequiredService<ColourHelper>();

    public static HtmlRenderRequest Parse(string json) =>
        JsonSerializer.Deserialize<HtmlRenderRequest>(json, JsonOptions) ?? throw new InvalidOperationException("Invalid test JSON.");

    public static Task<string> RenderAsync(string json) => CreateService().RenderAsync(Parse(json));

    public static IDictionary<string, string[]> Validate(string json) => CreateService().Validate(Parse(json));

    public static int CountOccurrences(string source, string value)
    {
        var count = 0;
        var index = 0;
        while ((index = source.IndexOf(value, index, StringComparison.Ordinal)) >= 0)
        {
            count++;
            index += value.Length;
        }

        return count;
    }
}
