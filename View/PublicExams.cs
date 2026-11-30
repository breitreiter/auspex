using System.Text.Json.Nodes;

namespace Auspex.View;

/// <summary>A published root's <c>public.json</c> (<c>public/1</c>): the exams anyone may read with no sign-in. It is the
/// deployment's choice, not the exam's, so whoever deploys writes it (hosting/deploy.sh, from <c>--public</c>), never <c>auspex publish</c>. Read only in the sign-in mode:
/// under <c>--public</c> every exam in the root is public. No file means none is.</summary>
public static class PublicExams
{
    public const string File = "public.json";
    public const string Schema = "public/1";

    /// <summary>The public exams, or what is wrong with the file, said for whoever deploys.</summary>
    public static (IReadOnlySet<string>? Exams, string? Problem) Read(string root)
    {
        var path = Path.Combine(root, File);
        if (!System.IO.File.Exists(path)) return (new HashSet<string>(), null);
        JsonNode? node;
        try { node = JsonNode.Parse(System.IO.File.ReadAllText(path)); }
        catch (System.Text.Json.JsonException e) { return (null, $"{path}: not JSON ({e.Message})"); }
        if (node?["schema"]?.GetValue<string>() != Schema) return (null, $"{path}: schema must be \"{Schema}\"");
        if (node["exams"] is not JsonArray list || list.Any(e => e is not JsonValue v || !v.TryGetValue<string>(out _)))
            return (null, $"{path}: exams must be a list of exam names");
        var exams = list.Select(e => e!.GetValue<string>()).ToHashSet(StringComparer.Ordinal);
        var held = Bank.Exams(root).ToHashSet(StringComparer.Ordinal);
        if (exams.FirstOrDefault(e => !held.Contains(e)) is { } absent) return (null, $"{path}: '{absent}' is listed as public but has no bank in this root");
        return (exams, null);
    }
}
