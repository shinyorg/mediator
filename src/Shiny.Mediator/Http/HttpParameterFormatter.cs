using System.Collections;
using System.Globalization;

namespace Shiny.Mediator.Http;


/// <summary>
/// Formats route, query and header values for source-generated HTTP handlers. Values are written with the
/// invariant culture, so a URL is the same on every device, and route and query values are URL-encoded.
/// </summary>
public static class HttpParameterFormatter
{
    /// <summary>
    /// Formats a single value as culture-invariant text, or returns <c>null</c> for a <c>null</c> value.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item><see cref="DateTimeOffset"/> and <see cref="DateTime"/>: round-trip ISO 8601 (<c>O</c>)</item>
    /// <item><see cref="DateOnly"/>: <c>yyyy-MM-dd</c></item>
    /// <item><see cref="TimeOnly"/>: <c>HH:mm:ss</c>, with fractional seconds when present</item>
    /// <item><see cref="TimeSpan"/>: constant format (<c>c</c>)</item>
    /// <item><see cref="bool"/>: <c>true</c> / <c>false</c></item>
    /// <item>Enums: the member name, or the underlying number when <paramref name="enumAsNumber"/> is set</item>
    /// <item><c>byte[]</c>: base64</item>
    /// <item>Other <see cref="IFormattable"/> values (numbers, <see cref="Guid"/>…): the invariant culture</item>
    /// </list>
    /// </remarks>
    /// <param name="value">The value to format.</param>
    /// <param name="enumAsNumber">Write enums as their underlying number instead of their member name.</param>
    public static string? Format(object? value, bool enumAsNumber = false) => value switch
    {
        null => null,
        string s => s,
        bool b => b ? "true" : "false",
        DateTimeOffset dto => dto.ToString("O", CultureInfo.InvariantCulture),
        DateTime dt => dt.ToString("O", CultureInfo.InvariantCulture),
        DateOnly d => d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
        TimeOnly t => t.ToString(t.Ticks % TimeSpan.TicksPerSecond == 0 ? "HH:mm:ss" : "HH:mm:ss.FFFFFFF", CultureInfo.InvariantCulture),
        TimeSpan ts => ts.ToString("c", CultureInfo.InvariantCulture),
        Enum e => enumAsNumber ? FormatEnumNumber(e) : e.ToString(),
        byte[] bytes => Convert.ToBase64String(bytes),
        IFormattable f => f.ToString(null, CultureInfo.InvariantCulture),
        _ => value.ToString()
    };


    /// <summary>
    /// Formats a route value and URL-encodes it. Reserved characters, including <c>/</c>, are escaped.
    /// A <c>null</c> value becomes an empty string.
    /// </summary>
    /// <param name="value">The route value.</param>
    /// <param name="enumAsNumber">Write enums as their underlying number instead of their member name.</param>
    public static string FormatPath(object? value, bool enumAsNumber = false)
        => Uri.EscapeDataString(Format(value, enumAsNumber) ?? String.Empty);


    /// <summary>
    /// Formats a header value. A collection is written as a comma-separated list. Header values are not URL-encoded.
    /// </summary>
    /// <param name="value">The header value.</param>
    /// <param name="enumAsNumber">Write enums as their underlying number instead of their member name.</param>
    public static string? FormatHeader(object? value, bool enumAsNumber = false)
    {
        if (!IsCollection(value))
            return Format(value, enumAsNumber);

        var items = ((IEnumerable)value!)
            .Cast<object?>()
            .Where(x => x != null)
            .Select(x => Format(x, enumAsNumber));

        return String.Join(",", items);
    }


    /// <summary>
    /// Adds a header formatted by <see cref="FormatHeader"/> to <paramref name="httpRequest"/>. A <c>null</c> value is skipped.
    /// </summary>
    /// <param name="httpRequest">The outgoing request.</param>
    /// <param name="name">The header name.</param>
    /// <param name="value">The header value.</param>
    /// <param name="enumAsNumber">Write enums as their underlying number instead of their member name.</param>
    public static void AddHeader(HttpRequestMessage httpRequest, string name, object? value, bool enumAsNumber = false)
    {
        var formatted = FormatHeader(value, enumAsNumber);
        if (formatted != null)
            httpRequest.Headers.Add(name, formatted);
    }


    /// <summary>
    /// Appends <paramref name="name"/>=<paramref name="value"/> to <paramref name="route"/> as a URL-encoded
    /// query parameter, starting the query string with <c>?</c> or continuing it with <c>&amp;</c>.
    /// A <c>null</c> value is skipped. A collection repeats the parameter once per non-null item (<c>?tag=a&amp;tag=b</c>).
    /// </summary>
    /// <param name="route">The route built so far.</param>
    /// <param name="name">The query parameter name.</param>
    /// <param name="value">The query value.</param>
    /// <param name="enumAsNumber">Write enums as their underlying number instead of their member name.</param>
    /// <returns>The route with the parameter appended.</returns>
    public static string AppendQuery(string route, string name, object? value, bool enumAsNumber = false)
    {
        if (value == null)
            return route;

        var values = IsCollection(value)
            ? ((IEnumerable)value).Cast<object?>().Where(x => x != null)
            : [value];

        var encodedName = Uri.EscapeDataString(name);
        foreach (var item in values)
        {
            var separator = route.Contains('?') ? '&' : '?';
            route += separator + encodedName + "=" + Uri.EscapeDataString(Format(item, enumAsNumber) ?? String.Empty);
        }
        return route;
    }


    // strings and byte[] (base64) are single values even though they are enumerable
    static bool IsCollection(object? value) => value is IEnumerable and not string and not byte[];


    static string FormatEnumNumber(Enum value)
    {
        var underlying = Convert.ChangeType(value, Enum.GetUnderlyingType(value.GetType()), CultureInfo.InvariantCulture);
        return ((IFormattable)underlying).ToString(null, CultureInfo.InvariantCulture);
    }
}
