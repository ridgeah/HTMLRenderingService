using Progressive.HtmlRendering.API.Models;

namespace Progressive.HtmlRendering.API.Interfaces;

public interface IHtmlRenderingService
{
    IReadOnlyCollection<ComponentDescriptor> GetSupportedComponents();

    IDictionary<string, string[]> Validate(HtmlRenderRequest? request);

    Task<string> RenderAsync(HtmlRenderRequest request, CancellationToken cancellationToken = default);
}
