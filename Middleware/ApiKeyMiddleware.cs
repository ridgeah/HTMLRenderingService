using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Progressive.HtmlRendering.API.Configuration;

namespace Progressive.HtmlRendering.API.Middleware;

/// <summary>
/// Validates the configured API key header. The health check and API documentation are exempt.
/// Fails closed when authentication is enabled but no keys are configured.
/// </summary>
public sealed class ApiKeyMiddleware(RequestDelegate next, IOptionsMonitor<ApiKeyOptions> options, ILogger<ApiKeyMiddleware> logger)
{
    private static readonly PathString[] ExemptPaths = ["/api/health", "/scalar", "/openapi"];

    public async Task InvokeAsync(HttpContext context, IProblemDetailsService problemDetails)
    {
        var settings = options.CurrentValue;
        if (!settings.Enabled || ExemptPaths.Any(p => context.Request.Path.StartsWithSegments(p, StringComparison.OrdinalIgnoreCase)))
        {
            await next(context);
            return;
        }

        var keys = settings.Keys?.Where(k => !string.IsNullOrWhiteSpace(k)).ToArray() ?? [];
        if (keys.Length == 0)
        {
            logger.LogWarning("API key authentication is enabled but no API keys are configured. Request rejected.");
        }

        if (keys.Length == 0
            || !context.Request.Headers.TryGetValue(settings.HeaderName, out var supplied)
            || !keys.Any(k => FixedTimeEquals(k, supplied.ToString())))
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            await problemDetails.WriteAsync(new ProblemDetailsContext
            {
                HttpContext = context,
                ProblemDetails = new ProblemDetails
                {
                    Status = StatusCodes.Status401Unauthorized,
                    Title = "Unauthorized",
                    Detail = $"A valid API key must be supplied in the '{settings.HeaderName}' header."
                }
            });
            return;
        }

        await next(context);
    }

    private static bool FixedTimeEquals(string expected, string actual) =>
        CryptographicOperations.FixedTimeEquals(
            SHA256.HashData(Encoding.UTF8.GetBytes(expected)),
            SHA256.HashData(Encoding.UTF8.GetBytes(actual)));
}
