using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Progressive.HtmlRendering.API.Models;

/// <summary>
/// A generic component definition. The component type selects the renderer, while the
/// remaining JSON properties are captured dynamically and bound to the renderer's own model.
/// </summary>
public sealed class HtmlComponent
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);

    public string? Type { get; set; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? Properties { get; set; }

    public bool TryGetOptions<TModel>([NotNullWhen(true)] out TModel? model, out string? error)
        where TModel : class, new()
    {
        try
        {
            model = GetOptions<TModel>();
            error = null;
            return true;
        }
        catch (JsonException ex)
        {
            model = null;
            error = ex.Path is null ? "Invalid property value." : $"Invalid value for property '{ex.Path.TrimStart('$', '.')}'.";
            return false;
        }
    }

    public TModel GetOptions<TModel>() where TModel : class, new()
    {
        if (Properties is null || Properties.Count == 0)
        {
            return new TModel();
        }

        var element = JsonSerializer.SerializeToElement(Properties, SerializerOptions);
        return element.Deserialize<TModel>(SerializerOptions) ?? new TModel();
    }
}
