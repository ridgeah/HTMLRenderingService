using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Options;
using Progressive.HtmlRendering.API.Configuration;
using Progressive.HtmlRendering.API.Models;

namespace Progressive.HtmlRendering.API.Helpers;

/// <summary>
/// Converts dynamic JSON values into display text and evaluates conditional formatting rules.
/// </summary>
public sealed partial class FormattingHelper
{
    public static readonly IReadOnlyList<string> SupportedDataTypes = ["auto", "string", "number", "date", "boolean"];

    public static readonly IReadOnlyList<string> SupportedOperators =
    [
        "equals", "notEquals", "greaterThan", "greaterThanOrEqual", "lessThan", "lessThanOrEqual", "contains", "isEmpty", "isNotEmpty"
    ];

    public static readonly IReadOnlyList<string> SupportedAggregates = ["sum", "average", "count", "min", "max"];

    private readonly RenderingOptions _options;
    private readonly TimeZoneInfo _timeZone;

    public FormattingHelper(IOptions<RenderingOptions> options)
    {
        _options = options.Value;
        Culture = ResolveCulture(_options.CultureName);
        _timeZone = ResolveTimeZone(_options.TimeZoneId);
    }

    public CultureInfo Culture { get; }

    public static bool IsNumberFormat(string? format) => format is not null && NumberFormatPattern().IsMatch(format);

    public static bool IsDateFormat(string? format) => format is not null && DateFormatPattern().IsMatch(format);

    public static bool IsSupported(IReadOnlyList<string> values, string? value) =>
        value is not null && values.Contains(value.Trim(), StringComparer.OrdinalIgnoreCase);

    public DateTimeOffset ToLocalTime(DateTimeOffset utc) => TimeZoneInfo.ConvertTime(utc, _timeZone);

    public string FormatGeneratedAt(DateTimeOffset value) => value.ToString(_options.GeneratedDateTimeFormat, Culture);

    public static bool IsEmpty(JsonElement? value) =>
        value is null
        || value.Value.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined
        || (value.Value.ValueKind == JsonValueKind.String && string.IsNullOrWhiteSpace(value.Value.GetString()));

    public string FormatValue(JsonElement? value, string? dataType, string? format, string? nullText = null, string? trueText = null, string? falseText = null)
    {
        if (value is null || value.Value.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined)
        {
            return nullText ?? string.Empty;
        }

        var element = value.Value;
        var yes = trueText ?? "Yes";
        var no = falseText ?? "No";

        switch (dataType?.Trim().ToLowerInvariant())
        {
            case "string":
                return GetText(element);
            case "boolean":
                return TryGetBoolean(element, out var flag) ? (flag ? yes : no) : GetText(element);
            case "number":
                return TryGetDecimal(element, out var number) ? FormatNumber(number, format) : GetText(element);
            case "date":
                return TryGetDate(element, out var date) ? FormatDate(date, format) : GetText(element);
        }

        return element.ValueKind switch
        {
            JsonValueKind.True => yes,
            JsonValueKind.False => no,
            JsonValueKind.Number => TryGetDecimal(element, out var n) ? FormatNumber(n, format) : element.GetRawText(),
            JsonValueKind.String when IsNumberFormat(format) && TryGetDecimal(element, out var s) => FormatNumber(s, format),
            JsonValueKind.String when IsDateFormat(format) && TryGetDate(element, out var d) => FormatDate(d, format),
            _ => GetText(element)
        };
    }

    public string FormatNumber(decimal value, string? format) =>
        IsNumberFormat(format) ? value.ToString(format, Culture) : value.ToString(Culture);

    public string FormatDate(DateTime value, string? format) =>
        value.ToString(IsDateFormat(format) ? format : _options.DefaultDateFormat, Culture);

    public bool TryGetDecimal(JsonElement? value, out decimal number)
    {
        number = 0;
        if (value is null)
        {
            return false;
        }

        return value.Value.ValueKind switch
        {
            JsonValueKind.Number => value.Value.TryGetDecimal(out number),
            JsonValueKind.String => decimal.TryParse(value.Value.GetString(), NumberStyles.Number, Culture, out number),
            _ => false
        };
    }

    public bool TryGetDate(JsonElement? value, out DateTime date)
    {
        date = default;
        if (value is null || value.Value.ValueKind != JsonValueKind.String)
        {
            return false;
        }

        if (value.Value.TryGetDateTime(out date))
        {
            return true;
        }

        var text = value.Value.GetString();
        return !string.IsNullOrWhiteSpace(text)
            && !decimal.TryParse(text, NumberStyles.Number, CultureInfo.InvariantCulture, out _)
            && DateTime.TryParse(text, Culture, DateTimeStyles.AllowWhiteSpaces, out date);
    }

    public bool Evaluate(ConditionalFormattingRule rule, JsonElement? value)
    {
        var op = rule.Operator?.Trim().ToLowerInvariant();
        var isEmpty = IsEmpty(value);

        switch (op)
        {
            case "isempty":
                return isEmpty;
            case "isnotempty":
                return !isEmpty;
        }

        if (isEmpty)
        {
            return op == "notequals" ? !IsEmpty(rule.Value) : op == "equals" && IsEmpty(rule.Value);
        }

        if (op == "contains")
        {
            return GetText(value!.Value).Contains(rule.Value is null ? string.Empty : GetText(rule.Value.Value), StringComparison.OrdinalIgnoreCase);
        }

        int comparison;
        if (TryGetDecimal(value, out var left) && TryGetDecimal(rule.Value, out var right))
        {
            comparison = left.CompareTo(right);
        }
        else if (TryGetDate(value, out var leftDate) && TryGetDate(rule.Value, out var rightDate))
        {
            comparison = leftDate.CompareTo(rightDate);
        }
        else
        {
            var expected = rule.Value is null ? string.Empty : GetText(rule.Value.Value);
            comparison = string.Compare(GetText(value!.Value), expected, StringComparison.OrdinalIgnoreCase);
        }

        return op switch
        {
            "equals" => comparison == 0,
            "notequals" => comparison != 0,
            "greaterthan" => comparison > 0,
            "greaterthanorequal" => comparison >= 0,
            "lessthan" => comparison < 0,
            "lessthanorequal" => comparison <= 0,
            _ => false
        };
    }

    public static string GetText(JsonElement element) => element.ValueKind switch
    {
        JsonValueKind.String => element.GetString() ?? string.Empty,
        JsonValueKind.True => "true",
        JsonValueKind.False => "false",
        JsonValueKind.Null or JsonValueKind.Undefined => string.Empty,
        _ => element.GetRawText()
    };

    private static bool TryGetBoolean(JsonElement element, out bool value)
    {
        value = false;
        switch (element.ValueKind)
        {
            case JsonValueKind.True:
                value = true;
                return true;
            case JsonValueKind.False:
                return true;
            case JsonValueKind.String:
                return bool.TryParse(element.GetString(), out value);
            case JsonValueKind.Number when element.TryGetInt32(out var i) && i is 0 or 1:
                value = i == 1;
                return true;
            default:
                return false;
        }
    }

    private static CultureInfo ResolveCulture(string name)
    {
        try
        {
            return CultureInfo.GetCultureInfo(name);
        }
        catch (CultureNotFoundException)
        {
            return CultureInfo.InvariantCulture;
        }
    }

    private static TimeZoneInfo ResolveTimeZone(string id)
    {
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById(id);
        }
        catch (Exception ex) when (ex is TimeZoneNotFoundException or InvalidTimeZoneException)
        {
            return TimeZoneInfo.Utc;
        }
    }

    [GeneratedRegex("^(?:[CcFfNnPp]\\d{0,4}|[#0,.]{1,30})$")]
    private static partial Regex NumberFormatPattern();

    [GeneratedRegex("^(?=.*[dMyHhms])[dMyHhmsft/\\-.:, T]{1,40}$")]
    private static partial Regex DateFormatPattern();
}
