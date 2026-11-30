using System.Reflection;
using Progressive.HtmlRendering.API.Helpers;
using Progressive.HtmlRendering.API.Interfaces;
using Progressive.HtmlRendering.API.Layouts;
using Progressive.HtmlRendering.API.Services;

namespace Progressive.HtmlRendering.API.Configuration;

public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers options, helpers, the layout, the rendering service and every concrete
    /// <see cref="IComponentRenderer"/> in this assembly.
    /// </summary>
    public static IServiceCollection AddHtmlRendering(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<CorporateStyleOptions>()
            .Bind(configuration.GetSection(CorporateStyleOptions.SectionName))
            .Validate(o => o.IsValid(), "CorporateStyle configuration is invalid. Colours must be #RRGGBB values and sizes must be within supported ranges.")
            .ValidateOnStart();

        services.AddOptions<RenderingOptions>()
            .Bind(configuration.GetSection(RenderingOptions.SectionName))
            .Validate(o => o.IsValid(), "Rendering limits must be positive values.")
            .ValidateOnStart();

        services.AddOptions<ApiKeyOptions>()
            .Bind(configuration.GetSection(ApiKeyOptions.SectionName));

        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<ColourHelper>();
        services.AddSingleton<FormattingHelper>();
        services.AddSingleton<EmailLayout>();
        services.AddSingleton<IHtmlRenderingService, HtmlRenderingService>();
        services.AddComponentRenderers(typeof(ServiceCollectionExtensions).Assembly);

        return services;
    }

    public static IServiceCollection AddComponentRenderers(this IServiceCollection services, Assembly assembly)
    {
        var rendererTypes = assembly.GetTypes()
            .Where(t => t is { IsClass: true, IsAbstract: false } && typeof(IComponentRenderer).IsAssignableFrom(t));

        foreach (var type in rendererTypes)
        {
            services.AddSingleton(typeof(IComponentRenderer), type);
        }

        return services;
    }
}
