using System.Text;
using Microsoft.Extensions.Options;
using Progressive.HtmlRendering.API.Configuration;
using Progressive.HtmlRendering.API.Helpers;
using Progressive.HtmlRendering.API.Interfaces;
using Progressive.HtmlRendering.API.Models;

namespace Progressive.HtmlRendering.API.Renderers;

/// <summary>
/// Base class that binds the dynamic component properties to a strongly typed model and
/// provides shared, email-safe layout and validation helpers.
/// </summary>
public abstract class ComponentRendererBase<TModel> : IComponentRenderer where TModel : class, new()
{
    protected ComponentRendererBase(IOptions<CorporateStyleOptions> style, ColourHelper colours)
    {
        Style = style.Value;
        Colours = colours;
        Font = HtmlHelper.Encode(Style.FontFamily);
    }

    public abstract string ComponentType { get; }

    public abstract string Description { get; }

    public virtual RenderRegion Region => RenderRegion.Body;

    protected CorporateStyleOptions Style { get; }

    protected CorporatePalette Palette => Style.Colours;

    protected ColourHelper Colours { get; }

    protected string Font { get; }

    public void Validate(HtmlComponent component, ComponentValidationContext context)
    {
        if (!component.TryGetOptions<TModel>(out var model, out var error))
        {
            context.AddError(string.Empty, error ?? "Component properties are invalid.");
            return;
        }

        ValidateModel(model, context);
    }

    public Task<string> RenderAsync(HtmlComponent component, RenderContext context, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var html = new StringBuilder();
        Render(component.GetOptions<TModel>(), context, html);
        return Task.FromResult(html.ToString());
    }

    protected virtual void ValidateModel(TModel model, ComponentValidationContext context)
    {
    }

    protected abstract void Render(TModel model, RenderContext context, StringBuilder html);

    protected void AppendBlockStart(StringBuilder html, string? align = null)
    {
        html.Append("<table role=\"presentation\" width=\"100%\" cellpadding=\"0\" cellspacing=\"0\" border=\"0\" style=\"border-collapse:collapse;width:100%;\"><tr><td");
        if (align is not null)
        {
            html.Append(" align=\"").Append(align).Append('"');
        }

        html.Append(" style=\"padding:").Append(Style.ComponentSpacing).Append("px ")
            .Append(Style.ContentPadding).Append("px 0 ").Append(Style.ContentPadding).Append("px;\">");
    }

    protected static void AppendBlockEnd(StringBuilder html) => html.Append("</td></tr></table>");

    protected static void ValidateRequiredText(ComponentValidationContext context, string property, string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            context.AddError(property, $"The '{property}' property is required.");
        }
    }

    protected void ValidateColour(ComponentValidationContext context, string property, string? token, IReadOnlyList<string>? permitted = null)
    {
        if (token is null)
        {
            return;
        }

        var allowed = permitted ?? ColourHelper.Tokens;
        if (!Colours.IsValidToken(token) || !allowed.Contains(token.Trim(), StringComparer.OrdinalIgnoreCase))
        {
            context.AddError(property, $"Invalid colour token '{token}'. Permitted values: {string.Join(", ", allowed)}.");
        }
    }

    protected static void ValidateAlignment(ComponentValidationContext context, string property, string? value)
    {
        if (!HtmlHelper.TryNormalizeAlignment(value, out _))
        {
            context.AddError(property, $"Invalid alignment '{value}'. Permitted values: left, center, right.");
        }
    }
}
