using System.Net;
using System.Text.Json.Nodes;

namespace Auspex;

enum KeyCheckStatus { Ok, Failed, NotAvailable }

/// <summary>
/// What the key check found. On <see cref="KeyCheckStatus.Ok"/>, the model ids the key can reach, sorted. On
/// <see cref="KeyCheckStatus.Failed"/>, the provider's own words (the key redacted) and a plain reading of them that
/// is the same for every dialect. <see cref="KeyCheckStatus.NotAvailable"/> is a place that cannot list models with
/// a key alone (Azure, a decisions endpoint), one with no endpoint yet, or one that names a variable set nowhere.
/// </summary>
record KeyCheckResult(KeyCheckStatus Status, List<string> Models, string? Words = null, string? Reading = null)
{
    public static KeyCheckResult Ok(IEnumerable<string> models) => new(KeyCheckStatus.Ok, models.Distinct().Order(StringComparer.Ordinal).ToList());
    public static KeyCheckResult Failed(string words, string reading) => new(KeyCheckStatus.Failed, [], words, reading);
    public static KeyCheckResult NotAvailable(string reading) => new(KeyCheckStatus.NotAvailable, [], null, reading);
}

/// <summary>
/// The key check: ask the provider for its model list. It costs nothing and uses no tokens, proves the key, and
/// says which models the key can reach. Setup picks none of them. A dialect is how one endpoint is asked; which
/// applies is read from the config entry that holds the key (<see cref="Named.Places"/>).
/// </summary>
static class KeyCheck
{
    public const string Gemini = "gemini", Anthropic = "anthropic", OpenAI = "openai", OpenRouter = "openrouter", Compatible = "openai-compatible";

    public const string Refused = "the key was refused";

    static readonly HttpClient DefaultHttp = new() { Timeout = TimeSpan.FromSeconds(20) };

    /// <summary>Where a vendor's own API is when the entry names no endpoint.</summary>
    static string? BaseOf(string dialect) => dialect switch
    {
        Gemini => "https://generativelanguage.googleapis.com", Anthropic => "https://api.anthropic.com", OpenAI => "https://api.openai.com", OpenRouter => "https://openrouter.ai/api", _ => null,
    };

    /// <summary>An OpenAI-dialect endpoint's own: OpenRouter proves a key on an endpoint of its own, since its model list is public.</summary>
    public static string DialectAt(string endpoint) => endpoint.Contains("://openrouter.ai/", StringComparison.OrdinalIgnoreCase) ? OpenRouter : Compatible;

    /// <summary>
    /// <paramref name="endpoint"/> is the entry's own: for an OpenAI-compatible place the <c>/v1</c> URL, and without
    /// it the check is not available; for a vendor's dialect the root, the vendor's own API when none is given.
    /// <paramref name="secrets"/> is every value that must not be shown, the key among them: each is taken out of
    /// whatever the provider or the network said, as it is and URL-encoded, before anything is cut or returned.
    /// <paramref name="headers"/> are the entry's own, sent as they are. Whatever goes wrong is an answer, never an exception.
    /// </summary>
    public static async Task<KeyCheckResult> RunAsync(string dialect, string? key, string? endpoint = null, HttpClient? http = null, CancellationToken ct = default,
        IReadOnlyCollection<string>? secrets = null, IReadOnlyDictionary<string, string>? headers = null)
    {
        var hidden = (secrets ?? []).Append(key ?? "").Where(s => s.Length >= 4).SelectMany(s => new[] { s, Uri.EscapeDataString(s) }).Distinct().OrderByDescending(s => s.Length).ToList();
        string Clean(string? text) => Excerpt(hidden.Aggregate(text ?? "", (t, secret) => t.Replace(secret, "****")));
        var result = await Ask(dialect, key, endpoint, http ?? DefaultHttp, headers ?? new Dictionary<string, string>(), ct);
        return result.Status == KeyCheckStatus.Failed ? result with { Words = Clean(result.Words), Reading = Clean(result.Reading) } : result;
    }

    static async Task<KeyCheckResult> Ask(string dialect, string? key, string? endpoint, HttpClient http, IReadOnlyDictionary<string, string> more, CancellationToken ct)
    {
        var root = (endpoint ?? BaseOf(dialect))?.TrimEnd('/');
        // A vendor's dialect is asked at the root: an entry that names the /v1 URL means the same place.
        if (dialect is OpenRouter or OpenAI or Anthropic && root is not null && root.EndsWith("/v1", StringComparison.Ordinal)) root = root[..^3];
        (string, string)[] With(params (string, string)[] own) => [.. own, .. more.Select(h => (h.Key, h.Value))];
        const string NotAnAddress = "the endpoint is not an address that can be asked (it needs http:// or https://), or it answered in another shape; is it right?";
        if (root is not null && !(Uri.TryCreate(root, UriKind.Absolute, out var address) && address.Scheme is "http" or "https")) return KeyCheckResult.Failed("", NotAnAddress);
        try
        {
            return dialect switch
            {
                Gemini => await ListGemini(http, root!, key ?? "", ct, With(("x-goog-api-key", key ?? ""))),
                Anthropic => await List(http, $"{root}/v1/models?limit=1000", ct, With(("x-api-key", key ?? ""), ("anthropic-version", "2023-06-01"))),
                OpenAI => await List(http, $"{root}/v1/models", ct, With(Bearer(key))),
                OpenRouter => await ListOpenRouter(http, root!, ct, With(Bearer(key))),
                Compatible when root is null => KeyCheckResult.NotAvailable("no endpoint yet"),
                Compatible => await List(http, $"{root}/models", ct, With(key is { Length: > 0 } ? [Bearer(key)] : [])),
                _ => KeyCheckResult.NotAvailable($"no key check for {dialect}"),
            };
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException)
        {
            var host = Uri.TryCreate(root, UriKind.Absolute, out var u) ? u.Host : "the endpoint";
            return KeyCheckResult.Failed(e.InnerException?.Message ?? e.Message, $"could not reach {host}; is the endpoint right?");
        }
        // An address with no scheme, a header no request takes, an answer of another shape: said, never thrown.
        catch (Exception e) when (e is InvalidOperationException or NotSupportedException or UriFormatException or FormatException or ArgumentException or NullReferenceException or System.Text.Json.JsonException)
        {
            return KeyCheckResult.Failed(e.Message, NotAnAddress);
        }
    }

    /// <summary>Gemini lists embedding and other non-chat models too; only those that generate content are kept.</summary>
    static async Task<KeyCheckResult> ListGemini(HttpClient http, string root, string key, CancellationToken ct, (string, string)[] headers)
    {
        var (body, failed) = await Get(http, $"{root}/v1beta/models?pageSize=1000", ct, headers);
        if (failed is not null) return failed;
        if (body?["models"] is not JsonArray listed) return KeyCheckResult.Failed(body?.ToJsonString() ?? "", "the answer was not a model list; is the endpoint right?");
        return KeyCheckResult.Ok(listed
            .Where(m => m!["supportedGenerationMethods"]?.AsArray().Any(x => (string?)x == "generateContent") == true)
            .Select(m => ((string)m!["name"]!).Replace("models/", "")));
    }

    /// <summary>OpenRouter's model list is public, so the key is proved by its own endpoint first.</summary>
    static async Task<KeyCheckResult> ListOpenRouter(HttpClient http, string root, CancellationToken ct, (string, string)[] headers)
    {
        var (_, failed) = await Get(http, $"{root}/v1/key", ct, headers);
        return failed ?? await List(http, $"{root}/v1/models", ct, headers);
    }

    /// <summary>The OpenAI-shaped list, which Anthropic, OpenRouter and every OpenAI-compatible server share: <c>data[].id</c>.</summary>
    static async Task<KeyCheckResult> List(HttpClient http, string url, CancellationToken ct, (string, string)[] headers)
    {
        var (body, failed) = await Get(http, url, ct, headers);
        if (failed is not null) return failed;
        return body?["data"] is JsonArray data
            ? KeyCheckResult.Ok(data.Select(m => (string?)m?["id"]).OfType<string>())
            : KeyCheckResult.Failed(body?.ToJsonString() ?? "", "the answer was not a model list; is the endpoint right?");
    }

    /// <summary>What comes back is as the provider said it: <see cref="RunAsync"/> takes every secret out and cuts it, once, on the way out.</summary>
    static async Task<(JsonNode? Body, KeyCheckResult? Failed)> Get(HttpClient http, string url, CancellationToken ct, (string Name, string Value)[] headers)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        foreach (var (name, value) in headers) request.Headers.TryAddWithoutValidation(name, value);
        using var response = await http.SendAsync(request, ct);
        var text = await response.Content.ReadAsStringAsync(ct);
        if (!response.IsSuccessStatusCode)
            return (null, KeyCheckResult.Failed(ProviderWords(text, response.StatusCode), Reading(response.StatusCode, text)));
        try { return (JsonNode.Parse(text), null); }
        catch (System.Text.Json.JsonException) { return (null, KeyCheckResult.Failed(text, "the answer was not JSON; is the endpoint right?")); }
    }

    /// <summary>How a refusal reads, the same for every kind. Gemini refuses a bad key with 400, not 401.</summary>
    internal static string Reading(HttpStatusCode status, string body) => (int)status switch
    {
        401 or 403 => Refused,
        400 when body.Contains("API key", StringComparison.OrdinalIgnoreCase) => Refused,
        404 => "this endpoint has no model list; is the endpoint right?",
        429 => "rate-limited or out of quota; the key itself may be fine",
        >= 500 => "the provider had an error; try again later",
        var code => $"the provider answered {code}",
    };

    /// <summary><c>error.message</c>, which all four vendors use, else the start of the body.</summary>
    static string ProviderWords(string body, HttpStatusCode status)
    {
        try
        {
            if (JsonNode.Parse(body)?["error"] is JsonNode error)
                return $"{(int)status} {(error is JsonValue ? (string?)error : (string?)error["message"])}";
        }
        catch (System.Text.Json.JsonException) { }
        return $"{(int)status} {body}";
    }

    static string Excerpt(string text)
    {
        var line = text.ReplaceLineEndings(" ").Trim();
        return line.Length <= 200 ? line : line[..200] + "…";
    }

    static (string, string) Bearer(string? key) => ("Authorization", $"Bearer {key}");
}
