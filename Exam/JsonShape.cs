using System.Collections;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace Auspex;

/// <summary>
/// A file someone wrote that does not fit what Auspex reads, said in their words: what was expected at the path and
/// what is there, never a .NET type name. Malformed JSON keeps the deserializer's words with a line and column.
/// </summary>
public static class JsonShape
{
    const string Converted = "The JSON value could not be converted";

    /// <summary>The path as every other problem names a field: <c>stages[0].checks</c>, not <c>$.stages[0].checks</c>.</summary>
    public static string Field(JsonException e) => (e.Path ?? "$") switch { "$" => "", var p when p.StartsWith("$.") => p[2..], var p => p[1..] };

    public static string Said<T>(JsonException e, string json) => Said(e, typeof(T), json);

    public static string Said(JsonException e, Type root, string json)
    {
        var words = e.Message.Split(" Path:")[0];
        if (!words.StartsWith(Converted))
            return e.LineNumber is { } line ? $"not valid JSON at line {line + 1}, column {e.BytePositionInLine + 1}: {words}" : words;
        var segments = Segments(e.Path ?? "$");
        var expected = TypeAt(root, segments) is { } type ? Describe(type) : "a value of another shape";
        var found = Found(json, segments);
        return $"expected {expected}{(found is null ? "" : $", found {found}")}; see docs/configuration.md";
    }

    /// <summary>
    /// Every field of an object that its record does not declare, by path. The deserializer drops them silently, so an
    /// invented or misspelt field would look accepted. A free-form object (a Check's spec, an `expect`) is not looked
    /// into, and a key starting `//` is a comment.
    /// </summary>
    public static IEnumerable<string> Unknown<T>(string json) =>
        Unknown(JsonNode.Parse(json, documentOptions: new() { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true }), typeof(T), "");

    static IEnumerable<string> Unknown(JsonNode? node, Type type, string at)
    {
        type = Nullable.GetUnderlyingType(type) ?? type;
        if (typeof(JsonNode).IsAssignableFrom(type)) return [];
        if (node is JsonArray list && ItemOf(type) is { } item) return list.SelectMany((n, i) => Unknown(n, item, $"{at}[{i}]"));
        if (node is not JsonObject fields) return [];
        var values = DictionaryValueOf(type);
        return fields.SelectMany(f =>
        {
            var path = at.Length == 0 ? f.Key : $"{at}.{f.Key}";
            if (values is not null) return Unknown(f.Value, values, path);
            if (f.Key.StartsWith("//")) return [];
            return PropertyOf(type, f.Key) is { } p && p.GetCustomAttribute<JsonIgnoreAttribute>() is null ? Unknown(f.Value, p.PropertyType, path) : [path];
        });
    }

    static readonly Regex Segment = new(@"\.([^.\[]+)|\['((?:[^']|'')*)'\]|\[(\d+)\]");

    // A segment is a field name, or an index when the int is set.
    static List<(string? Name, int? Index)> Segments(string path) =>
        Segment.Matches(path).Select(m => m.Groups[3].Success
            ? ((string?)null, (int?)int.Parse(m.Groups[3].Value))
            : (m.Groups[1].Success ? m.Groups[1].Value : m.Groups[2].Value.Replace("''", "'"), null)).ToList();

    static Type? TypeAt(Type type, List<(string? Name, int? Index)> segments)
    {
        Type? at = type;
        foreach (var (name, index) in segments)
        {
            at = Nullable.GetUnderlyingType(at!) ?? at;
            at = index is not null ? ItemOf(at!)
                : DictionaryValueOf(at!) ?? PropertyOf(at!, name!)?.PropertyType;
            if (at is null) return null;
        }
        return at;
    }

    static PropertyInfo? PropertyOf(Type type, string name) =>
        type.GetProperties(BindingFlags.Public | BindingFlags.Instance).FirstOrDefault(p =>
            string.Equals(p.GetCustomAttribute<JsonPropertyNameAttribute>()?.Name ?? JsonNamingPolicy.SnakeCaseLower.ConvertName(p.Name), name, StringComparison.OrdinalIgnoreCase));

    static Type? DictionaryValueOf(Type type) =>
        type.GetInterfaces().Append(type)
            .FirstOrDefault(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IDictionary<,>) && i.GetGenericArguments()[0] == typeof(string))
            ?.GetGenericArguments()[1];

    static Type? ItemOf(Type type) =>
        type.IsArray ? type.GetElementType()
        : type.GetInterfaces().Append(type)
            .FirstOrDefault(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IEnumerable<>))
            ?.GetGenericArguments()[0];

    static string Describe(Type type)
    {
        type = Nullable.GetUnderlyingType(type) ?? type;
        if (type == typeof(string)) return "a string";
        if (type == typeof(bool)) return "true or false";
        if (type == typeof(int) || type == typeof(long)) return "a whole number";
        if (type == typeof(double) || type == typeof(decimal) || type == typeof(float)) return "a number";
        if (type == typeof(JsonObject)) return "an object";
        if (type == typeof(JsonArray)) return "a list";
        if (DictionaryValueOf(type) is { } value) return $"an object of names, each to {Describe(value)}";
        if (typeof(IEnumerable).IsAssignableFrom(type) && ItemOf(type) is { } item) return $"a list, each item {Describe(item)}";
        return "an object";
    }

    static string? Found(string json, List<(string? Name, int? Index)> segments)
    {
        JsonNode? node;
        try { node = JsonNode.Parse(json, documentOptions: new() { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true }); }
        catch (JsonException) { return null; }
        foreach (var (name, index) in segments)
        {
            if (node is JsonArray a && index is int i && i < a.Count) node = a[i];
            else if (node is JsonObject o && name is not null && o.TryGetPropertyValue(name, out var v)) node = v;
            else return null;
        }
        return node switch
        {
            null => "null",
            JsonObject => "an object",
            JsonArray => "a list",
            JsonValue v => v.GetValueKind() switch
            {
                JsonValueKind.String => $"the string {v.ToJsonString()}",
                JsonValueKind.Number => $"the number {v.ToJsonString()}",
                JsonValueKind.True => "true",
                JsonValueKind.False => "false",
                _ => null,
            },
            _ => null,
        };
    }
}
