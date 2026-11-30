using Microsoft.Extensions.Options;
using Progressive.HtmlRendering.API.Configuration;
using Progressive.HtmlRendering.API.Helpers;
using Progressive.HtmlRendering.API.Interfaces;
using Progressive.HtmlRendering.API.Layouts;
using Progressive.HtmlRendering.API.Models;
using Progressive.HtmlRendering.API.Renderers;

namespace Progressive.HtmlRendering.API.Services;

/// <summary>
/// Validates requests and orchestrates component rendering. Renderers are resolved by component type,
/// so new component types can be added without modifying this service.
/// </summary>
public sealed class HtmlRenderingService : IHtmlRenderingService
{
    private readonly Dictionary<string, IComponentRenderer> _renderers;
    private readonly EmailLayout _layout;
    private readonly FormattingHelper _formatting;
    private readonly TimeProvider _timeProvider;
    private readonly RenderingOptions _options;

    public HtmlRenderingService(
        IEnumerable<IComponentRenderer> renderers,
        EmailLayout layout,
        FormattingHelper formatting,
        TimeProvider timeProvider,
        IOptions<RenderingOptions> options)
    {
        _renderers = new Dictionary<string, IComponentRenderer>(StringComparer.OrdinalIgnoreCase);
        foreach (var renderer in renderers)
        {
            if (!_renderers.TryAdd(renderer.ComponentType, renderer))
            {
                throw new InvalidOperationException($"Multiple renderers are registered for component type '{renderer.ComponentType}'.");
            }
        }

        _layout = layout;
        _formatting = formatting;
        _timeProvider = timeProvider;
        _options = options.Value;
    }

    public IReadOnlyCollection<ComponentDescriptor> GetSupportedComponents() =>
        _renderers.Values
            .OrderBy(r => r.ComponentType, StringComparer.OrdinalIgnoreCase)
            .Select(r => new ComponentDescriptor(r.ComponentType, r.Description))
            .ToList();

    public IDictionary<string, string[]> Validate(HtmlRenderRequest? request)
    {
        var errors = new ValidationErrorCollection();

        if (request is null)
        {
            errors.Add("request", "A request body is required.");
            return errors.ToDictionary();
        }

        if (request.Components is null)
        {
            errors.Add("components", "The 'components' array is required.");
            return errors.ToDictionary();
        }

        if (request.Components.Count > _options.MaxComponents)
        {
            errors.Add("components", $"A document may contain at most {_options.MaxComponents} components.");
            return errors.ToDictionary();
        }

        for (var i = 0; i < request.Components.Count; i++)
        {
            var path = $"components[{i}]";
            var component = request.Components[i];

            if (component is null)
            {
                errors.Add(path, "Component cannot be null.");
                continue;
            }

            if (string.IsNullOrWhiteSpace(component.Type))
            {
                errors.Add($"{path}.type", "The 'type' property is required.");
                continue;
            }

            if (!_renderers.TryGetValue(component.Type.Trim(), out var renderer))
            {
                errors.Add($"{path}.type",
                    $"Unsupported component type '{component.Type}'. Supported types: {string.Join(", ", _renderers.Keys.Order(StringComparer.OrdinalIgnoreCase))}.");
                continue;
            }

            renderer.Validate(component, new ComponentValidationContext(request, errors, path));
        }

        return errors.ToDictionary();
    }

    public async Task<string> RenderAsync(HtmlRenderRequest request, CancellationToken cancellationToken = default)
    {
        var errors = Validate(request);
        if (errors.Count > 0)
        {
            throw new HtmlRenderValidationException(errors);
        }

        var generatedAt = _formatting.ToLocalTime(_timeProvider.GetUtcNow());
        var context = new RenderContext(request, generatedAt, _formatting.FormatGeneratedAt(generatedAt));
        var body = new List<string>();
        var footer = new List<string>();

        foreach (var component in BuildComponentSequence(request))
        {
            var renderer = _renderers[component.Type!.Trim()];
            var html = await renderer.RenderAsync(component, context, cancellationToken).ConfigureAwait(false);
            (renderer.Region == RenderRegion.Footer ? footer : body).Add(html);
        }

        return _layout.Build(request.Title, body, footer);
    }

    private IEnumerable<HtmlComponent> BuildComponentSequence(HtmlRenderRequest request)
    {
        var components = request.Components!.OfType<HtmlComponent>().ToList();

        bool Contains(string type) => components.Any(c => string.Equals(c.Type?.Trim(), type, StringComparison.OrdinalIgnoreCase));

        var hasTitle = !string.IsNullOrWhiteSpace(request.Title) || !string.IsNullOrWhiteSpace(request.Subtitle);
        if (hasTitle && _renderers.ContainsKey(HeaderRenderer.Type) && !Contains(HeaderRenderer.Type))
        {
            yield return new HtmlComponent { Type = HeaderRenderer.Type };
        }

        foreach (var component in components)
        {
            yield return component;
        }

        if (request.ShowFooter && _renderers.ContainsKey(FooterRenderer.Type) && !Contains(FooterRenderer.Type))
        {
            yield return new HtmlComponent { Type = FooterRenderer.Type };
        }
    }
}
