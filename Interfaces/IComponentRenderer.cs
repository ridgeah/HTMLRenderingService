using Progressive.HtmlRendering.API.Models;

namespace Progressive.HtmlRendering.API.Interfaces;

/// <summary>
/// Renders a single component type. Implementations are discovered and registered automatically.
/// </summary>
public interface IComponentRenderer
{
    /// <summary>The component type identifier, matched case-insensitively against the request.</summary>
    string ComponentType { get; }

    string Description { get; }

    RenderRegion Region { get; }

    void Validate(HtmlComponent component, ComponentValidationContext context);

    Task<string> RenderAsync(HtmlComponent component, RenderContext context, CancellationToken cancellationToken = default);
}
