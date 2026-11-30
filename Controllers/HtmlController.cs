using Microsoft.AspNetCore.Mvc;
using Progressive.HtmlRendering.API.Helpers;
using Progressive.HtmlRendering.API.Interfaces;
using Progressive.HtmlRendering.API.Models;

namespace Progressive.HtmlRendering.API.Controllers;

[ApiController]
[Route("api/html")]
public sealed class HtmlController(IHtmlRenderingService renderingService, ColourHelper colours) : ControllerBase
{
    private const string HtmlContentType = "text/html; charset=utf-8";

    /// <summary>
    /// Renders the supplied component document as an email-compatible HTML string.
    /// </summary>
    [HttpPost("render")]
    [Consumes("application/json")]
    [ProducesResponseType(typeof(string), StatusCodes.Status200OK, "text/html")]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized, "application/problem+json")]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status413PayloadTooLarge, "application/problem+json")]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError, "application/problem+json")]
    public async Task<IActionResult> Render([FromBody] HtmlRenderRequest request, CancellationToken cancellationToken)
    {
        var errors = renderingService.Validate(request);
        if (errors.Count > 0)
        {
            return ValidationProblem(new ValidationProblemDetails(errors)
            {
                Title = "The render request is invalid.",
                Status = StatusCodes.Status400BadRequest
            });
        }

        var html = await renderingService.RenderAsync(request, cancellationToken);
        return Content(html, HtmlContentType);
    }

    /// <summary>
    /// Lists the supported component types.
    /// </summary>
    [HttpGet("components")]
    [ProducesResponseType(typeof(IReadOnlyCollection<ComponentDescriptor>), StatusCodes.Status200OK)]
    public IActionResult GetComponents() => Ok(renderingService.GetSupportedComponents());

    /// <summary>
    /// Lists the available corporate colour tokens.
    /// </summary>
    [HttpGet("styles")]
    [ProducesResponseType(typeof(IReadOnlyList<ColourTokenDescriptor>), StatusCodes.Status200OK)]
    public IActionResult GetStyles() => Ok(colours.GetPalette());
}
