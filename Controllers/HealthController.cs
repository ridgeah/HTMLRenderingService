using System.Reflection;
using Microsoft.AspNetCore.Mvc;

namespace Progressive.HtmlRendering.API.Controllers;

[ApiController]
[Route("api/health")]
public sealed class HealthController(TimeProvider timeProvider) : ControllerBase
{
    private static readonly string Version =
        Assembly.GetExecutingAssembly().GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "1.0.0";

    /// <summary>
    /// Returns the current health status of the service.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult Get() => Ok(new
    {
        status = "Healthy",
        service = "Progressive.HtmlRendering.API",
        version = Version,
        timestampUtc = timeProvider.GetUtcNow()
    });
}
