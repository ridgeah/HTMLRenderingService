using Progressive.HtmlRendering.API.Configuration;
using Progressive.HtmlRendering.API.Middleware;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

var maxRequestBodySize = builder.Configuration.GetValue<long?>($"{RenderingOptions.SectionName}:{nameof(RenderingOptions.MaxRequestBodySizeBytes)}")
    ?? new RenderingOptions().MaxRequestBodySizeBytes;

builder.WebHost.ConfigureKestrel(options => options.Limits.MaxRequestBodySize = maxRequestBodySize);
builder.Services.Configure<IISServerOptions>(options => options.MaxRequestBodySize = maxRequestBodySize);

builder.Services.AddHtmlRendering(builder.Configuration);
builder.Services.AddControllers();
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi(options => options.AddDocumentTransformer<ApiKeySecuritySchemeTransformer>());

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Configuration.GetValue("ApiDocumentation:Enabled", app.Environment.IsDevelopment()))
{
    app.MapOpenApi();
    app.MapScalarApiReference(options => options.WithTitle("Progressive HTML Rendering API"));
}

if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}
app.UseMiddleware<ApiKeyMiddleware>();
app.MapControllers();

app.Run();

public partial class Program;
