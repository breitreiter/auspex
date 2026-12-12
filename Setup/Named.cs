using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace Auspex;

/// <summary>
/// A variable this machine's config names as <c>${NAME}</c>, with every place that names it. Every one is treated as a
/// secret: asked for unseen and never printed. Telling a key from an address by the field's name was tried for a day
/// and guessed wrong where it mattered (a token in a header, a key in a URL's path).
/// </summary>
record NamedVariable(string Name, List<string> Where);

/// <summary>
/// A place in the config that a key can be tried at, by asking for its model list: an nb provider, a vendor agent's
/// endpoint, a judge. <see cref="Dialect"/> is how (<see cref="KeyCheck"/>), null where nothing lists models with a
/// key alone; <see cref="Endpoint"/> and <see cref="Key"/> are as written, <c>${VAR}</c> and all.
/// </summary>
record KeyPlace(string Label, string? Dialect, string? Endpoint, string? Key, string? WhyNot = null, Dictionary<string, string>? Headers = null)
{
    public IEnumerable<string> Variables => Named.In(Endpoint).Concat(Named.In(Key)).Concat((Headers ?? []).Values.SelectMany(Named.In)).Distinct();
}

/// <summary>
/// What `auspex setup` goes by since 2026-12-12 (the user: setup exists to take a key without a coding agent handling
/// it, and nobody builds agent evals without a coding agent). The agent writes exams/auspex.json and exams/nb.json and
/// names each secret as <c>${VAR}</c>; setup reads those two files, asks a person for every variable set nowhere, and
/// tries each key where it is used. There is no catalogue of providers and no record of choices: a gateway is an
/// address and a variable like any other.
/// </summary>
static partial class Named
{
    [GeneratedRegex(@"\$\{([A-Za-z_][A-Za-z0-9_]*)\}")]
    private static partial Regex Variable();

    public static IEnumerable<string> In(string? text) => text is null ? [] : Variable().Matches(text).Select(m => m.Groups[1].Value);

    /// <summary>The text with each variable's value, or null when one is set nowhere.</summary>
    public static string? Resolved(string? text)
    {
        if (text is null) return null;
        var missing = false;
        var resolved = Variable().Replace(text, m => Environment.GetEnvironmentVariable(m.Groups[1].Value) is { Length: > 0 } v ? v : (missing = true, "").Item2);
        return missing ? null : resolved;
    }

    public static bool IsSet(string name) => Environment.GetEnvironmentVariable(name) is { Length: > 0 };

    static string ConfigFile(string examsDir) => Path.Combine(examsDir, Layout.AuspexConfigFile);
    static string NbFile(string examsDir) => Path.Combine(examsDir, SetupFiles.NbFile);

    /// <summary>A config file as a tree, comments allowed; null when it is missing. One that does not parse is refused with where.</summary>
    public static JsonObject? Read(string path)
    {
        if (!File.Exists(path)) return null;
        try { return JsonNode.Parse(File.ReadAllText(path), documentOptions: new() { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true }) as JsonObject; }
        catch (JsonException e) { throw new AuspexException($"{SetupCheck.Shown(path)}: {e.Message}"); }
    }

    /// <summary>Every variable the two files name, in the order met: an address before the key that goes with it, as config is usually written.</summary>
    public static List<NamedVariable> Variables(string examsDir)
    {
        var found = new List<NamedVariable>();
        void Walk(JsonNode? node, string file, string path, string field)
        {
            switch (node)
            {
                case JsonObject o:
                    foreach (var (name, child) in o)
                        if (!name.StartsWith("//", StringComparison.Ordinal)) Walk(child, file, path.Length == 0 ? name : $"{path}.{name}", name);
                    break;
                case JsonArray a:
                    for (var i = 0; i < a.Count; i++)
                        Walk(a[i], file, (a[i] as JsonObject)?["Name"] is JsonValue n && n.TryGetValue<string>(out var called) ? $"{path} \"{called}\"" : $"{path}[{i}]", field);
                    break;
                case JsonValue v when v.TryGetValue<string>(out var text):
                    foreach (var name in In(text))
                    {
                        var where = $"{file} {path}";
                        if (found.FindIndex(f => f.Name == name) is >= 0 and var at) found[at] = found[at] with { Where = [.. found[at].Where, where] };
                        else found.Add(new(name, [where]));
                    }
                    break;
            }
        }
        foreach (var path in new[] { ConfigFile(examsDir), NbFile(examsDir) }) Walk(Read(path), SetupCheck.Shown(path), "", "");
        return found;
    }

    /// <summary>Every place a key can be tried: nb's providers that are not Mock, each vendor agent's endpoint, each judge.</summary>
    public static List<KeyPlace> Places(string examsDir)
    {
        var places = new List<KeyPlace>();
        static string? Text(JsonNode? node) => node is JsonValue v && v.TryGetValue<string>(out var s) && s.Length > 0 ? s : null;
        var nbFile = SetupCheck.Shown(NbFile(examsDir));
        foreach (var entry in (Read(NbFile(examsDir))?["ChatProviders"] as JsonArray ?? []).OfType<JsonObject>())
        {
            var (name, provider, endpoint, key) = (Text(entry["Name"]) ?? "?", Text(entry["Provider"]) ?? Text(entry["Name"]), Text(entry["Endpoint"]), Text(entry["ApiKey"]));
            var headers = (entry["Headers"] as JsonObject ?? []).Where(h => Text(h.Value) is not null).ToDictionary(h => h.Key, h => Text(h.Value)!);
            // nb reads a provider's type without regard to case.
            if (string.Equals(provider, "Mock", StringComparison.OrdinalIgnoreCase) || (endpoint is null && key is null && headers.Count == 0)) continue;
            var label = $"{nbFile} provider \"{name}\"";
            places.Add((provider ?? "").ToLowerInvariant() switch
            {
                "gemini" => new(label, KeyCheck.Gemini, endpoint, key, Headers: headers),
                "anthropic" => new(label, KeyCheck.Anthropic, endpoint, key, Headers: headers),
                "openai" => new(label, KeyCheck.OpenAI, endpoint, key, Headers: headers),
                "localllm" when endpoint is null => new(label, null, null, key, "it has no Endpoint yet", headers),
                "localllm" => new(label, KeyCheck.Compatible, endpoint, key, Headers: headers),
                _ => new(label, null, endpoint, key, $"nb's {provider} lists no models with a key alone", headers),
            });
        }
        var config = Read(ConfigFile(examsDir));
        var configFile = SetupCheck.Shown(ConfigFile(examsDir));
        foreach (var (agent, node) in config?["agents"] as JsonObject ?? [])
        {
            var label = $"{configFile} agents.{agent}";
            var (endpoint, key) = (Text(node?["base_url"]), Text(node?["api_key"]));
            places.Add(endpoint is null ? new(label, null, null, key, "it has no base_url")
                : agent == Assistant.ClaudeCode ? new(label, KeyCheck.Anthropic, endpoint, key) : new(label, KeyCheck.Compatible, endpoint, key));
        }
        foreach (var (judge, node) in config?["judges"] as JsonObject ?? [])
        {
            var label = $"{configFile} judges.{judge}";
            var (endpoint, key) = (Text(node?["endpoint"]), Text(node?["api_key"]));
            places.Add(Text(node?["kind"]) == JudgeDef.Chat && endpoint is not null ? new(label, KeyCheck.Compatible, endpoint, key)
                : new(label, null, endpoint, key, endpoint is null ? "it has no endpoint" : "a decisions endpoint lists no models"));
        }
        return places;
    }

    /// <summary>The places whose key is written into the config itself and not named as a variable: what the design forbids, since a coding agent reads these files.</summary>
    public static List<string> LiteralKeys(string examsDir) =>
        Places(examsDir).Where(p => p.Key is { Length: > 0 } key && !In(key).Any()).Select(p => p.Label).ToList();

    /// <summary>
    /// Try one place: its model list, asked with its key and its own headers. Not tried when it has no way to, or a
    /// variable it names is set nowhere. Every variable's value is handed over as a secret, and so is the host of an
    /// endpoint a variable makes up, so none can come back in what is said.
    /// </summary>
    public static async Task<KeyCheckResult> Try(KeyPlace place, HttpClient? http = null)
    {
        if (place.Dialect is null) return KeyCheckResult.NotAvailable(place.WhyNot ?? "nothing to ask");
        if (place.Variables.FirstOrDefault(v => !IsSet(v)) is { } unset) return KeyCheckResult.NotAvailable($"{unset} is not set");
        var endpoint = Resolved(place.Endpoint);
        var secrets = place.Variables.Select(v => Environment.GetEnvironmentVariable(v)!).ToList();
        if (In(place.Endpoint).Any() && Uri.TryCreate(endpoint, UriKind.Absolute, out var address)) secrets.Add(address.Host);
        // An OpenAI-dialect endpoint is OpenRouter's by where it is, which is known only once its variables are.
        var dialect = place.Dialect == KeyCheck.Compatible && endpoint is not null ? KeyCheck.DialectAt(endpoint) : place.Dialect;
        return await KeyCheck.RunAsync(dialect, Resolved(place.Key), endpoint, http, secrets: secrets, headers: (place.Headers ?? []).ToDictionary(h => h.Key, h => Resolved(h.Value)!));
    }

    /// <summary>
    /// How a try came out, in one line that never holds a value: the models on success, the provider's words on a
    /// refusal. An OpenAI-dialect server "answered", since one that lists its models to anyone proves no key.
    /// </summary>
    public static string Said(KeyPlace place, KeyCheckResult result, int show = 0) => result.Status switch
    {
        KeyCheckStatus.Ok => $"{place.Label}: {(place.Dialect == KeyCheck.Compatible ? "answered" : "ok")}, {result.Models.Count} model{(result.Models.Count == 1 ? "" : "s")}"
            + (show > 0 && result.Models.Count > 0 ? $": {string.Join(", ", result.Models.Take(show))}{(result.Models.Count > show ? $", and {result.Models.Count - show} more" : "")}" : ""),
        KeyCheckStatus.Failed => $"{place.Label}: {result.Reading} ({result.Words})",
        _ => $"{place.Label}: not tried, {result.Reading}",
    };
}
