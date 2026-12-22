using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Auspex.View;

/// <summary>What an export wrote: the folder, how many pages, JSON answers and assets are in it, and the Tries its text
/// links to that the root does not hold, whose links are left as text.</summary>
public sealed record Exported(string Dir, int Pages, int Json, int Assets, IReadOnlyList<string> Absent);

/// <summary>
/// <c>auspex-view &lt;root&gt; --export &lt;dir&gt; &lt;exam&gt;</c>: one exam's pages as a folder of files, for a server
/// that serves only static files (project/plans/static-export.md; project/plans/team-viewer.md, part 6). It is not a
/// second front end: the server is started on loopback, every page reachable from the exam's page is fetched from it,
/// and what came back is written down. Only this file knows about files: an address becomes a directory with an
/// index.html, a query string becomes a directory named from its parameters, and every link is rewritten relative, so
/// the folder works under any path. What needs a server is left out: the list of exams, sign-in, a link that carries a key.
/// </summary>
public static partial class Export
{
    [GeneratedRegex("\\b(href|src)=\"([^\"]*)\"")]
    private static partial Regex Link();

    /// <summary>A link to the list of exams, which an export of one exam has none of: its text stays.</summary>
    [GeneratedRegex("<a href=\"/\">([^<]*)</a>")]
    private static partial Regex ToIndex();

    [GeneratedRegex("<a\\b[^>]*?\\bhref=\"([^\"]*)\"[^>]*>(.*?)</a>", RegexOptions.Singleline)]
    private static partial Regex Anchor();

    [GeneratedRegex("data-pick=\"([^\"]*)\"")]
    private static partial Regex Pick();

    [GeneratedRegex("(<wa-button id=\"share\"[^>]*?) data-url=\"([^\"]*)\"")]
    private static partial Regex Share();

    [GeneratedRegex("(<wa-button id=\"compare\"[^>]*?) data-to=\"[^\"]*\"")]
    private static partial Regex CompareButton();

    public static async Task<Exported> Run(string root, string exam, string dir)
    {
        if (Bank.FindExam(root, exam) is null) throw new InvalidOperationException($"{root} holds no exam named {exam}");
        dir = Path.GetFullPath(dir);
        if (Directory.Exists(dir) && Directory.EnumerateFileSystemEntries(dir).Any()) throw new InvalidOperationException($"{dir} is not empty: an export is written to a folder of its own");

        var (app, url) = await Server.Start(root, 0, open: true, local: true);
        try
        {
            using var client = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false }) { BaseAddress = new Uri(url), Timeout = TimeSpan.FromMinutes(10) };
            var home = "/" + Uri.EscapeDataString(exam);
            var pages = new Dictionary<string, string>();       // address -> html
            var moved = new Dictionary<string, string>();       // address -> the address it redirects to
            var broken = new List<string>();
            var absent = new Dictionary<string, string>();      // address -> the Try it names, which the root does not hold
            var queue = new Queue<(string Address, string From)>([(home, "")]);

            async Task Crawl()
            {
                while (queue.TryDequeue(out var next))
                {
                    var (address, from) = next;
                    if (pages.ContainsKey(address) || moved.ContainsKey(address) || absent.ContainsKey(address)) continue;
                    using var response = await client.GetAsync(address);
                    if (response.StatusCode is HttpStatusCode.Redirect or HttpStatusCode.MovedPermanently && response.Headers.Location is { } to)
                    {
                        moved[address] = Address(new Uri(new Uri(client.BaseAddress!, address), to)).Page;
                        queue.Enqueue((moved[address], from));
                        continue;
                    }
                    // An author may cite a Try that `publish` leaves out (one made from uncommitted files): the words stay, the link goes.
                    if (response.StatusCode == HttpStatusCode.NotFound && TryOf(address, home) is { } id && Bank.FindTryById(root, exam, id).Count == 0) { absent[address] = id; continue; }
                    if (response.StatusCode != HttpStatusCode.OK) { broken.Add($"{address} answered {(int)response.StatusCode}, linked from {from}"); continue; }
                    var html = pages[address] = await response.Content.ReadAsStringAsync();
                    foreach (Match m in Link().Matches(html))
                        if (Inside(address, WebUtility.HtmlDecode(m.Groups[2].Value), home, client.BaseAddress!) is { Asset: false } link) queue.Enqueue((link.Page, address));
                }
            }
            await Crawl();

            // Any two configurations compared: the server answers whichever pair is ticked, a folder holds every pair.
            var picks = Pick().Matches(pages.GetValueOrDefault(home) ?? "").Select(m => WebUtility.HtmlDecode(m.Groups[1].Value)).Distinct().ToList();
            var pairs = (from x in picks from y in picks where x != y select (x, y, Address: $"{home}/compare?configuration={Uri.EscapeDataString(x)}&against={Uri.EscapeDataString(y)}")).ToList();
            foreach (var pair in pairs) queue.Enqueue((pair.Address, home));
            await Crawl();
            if (broken.Count > 0) throw new InvalidOperationException("the export would hold links that lead nowhere:\n  " + string.Join("\n  ", broken.Take(20)));

            // Auspex's own JSON, where a page has one: the exam's, and a comparison's or coverage's at its own address.
            var json = new Dictionary<string, string>();
            foreach (var address in pages.Keys.Where(a => a == home || Share().Match(pages[a]) is { Success: true } s && s.Groups[2].Value.Length == 0))
            {
                using var response = await client.GetAsync(address + (address.Contains('?') ? "&" : "?") + "format=json");
                if (response.StatusCode == HttpStatusCode.OK) json[address] = await response.Content.ReadAsStringAsync();
            }

            string Resolve(string address) => moved.TryGetValue(address, out var to) ? Resolve(to) : address;
            foreach (var (address, html) in pages)
            {
                var file = FileOf(address, home);
                string To(string target) => Relative(file, target);
                var text = ToIndex().Replace(html, "<span>$1</span>");
                text = Anchor().Replace(text, m => Inside(address, WebUtility.HtmlDecode(m.Groups[1].Value), home, client.BaseAddress!) is { Asset: false } link && absent.ContainsKey(link.Page)
                    ? $"<span title=\"This try is not in this copy\">{m.Groups[2].Value}</span>" : m.Value);
                text = Link().Replace(text, m =>
                {
                    var value = WebUtility.HtmlDecode(m.Groups[2].Value);
                    if (Inside(address, value, home, client.BaseAddress!) is not { } link) return m.Value;
                    var target = link.Asset ? link.Page.TrimStart('/') : FileOf(Resolve(link.Page), home);
                    return $"{m.Groups[1].Value}=\"{WebUtility.HtmlEncode(To(target) + link.Fragment)}\"";
                });
                // Share copies the address of a file: this page's own JSON when it has one, the exam's otherwise.
                text = Share().Replace(text, m => $"{m.Groups[1].Value} data-file data-url=\"{WebUtility.HtmlEncode(To(JsonOf(json.ContainsKey(address) ? address : home, home)))}\"");
                if (address == home && pairs.Count > 0)
                    text = CompareButton().Replace(text, m => $"{m.Groups[1].Value} data-pairs=\"{WebUtility.HtmlEncode(JsonSerializer.Serialize(pairs.ToDictionary(p => $"{p.x}\n{p.y}", p => To(FileOf(Resolve(p.Address), home)))))}\"");
                Write(Path.Combine(dir, file), Encoding.UTF8.GetBytes(text));
            }
            foreach (var (address, body) in json.Where(j => j.Key == home || pages.ContainsKey(j.Key))) Write(Path.Combine(dir, JsonOf(address, home)), Encoding.UTF8.GetBytes(body));
            foreach (var asset in Server.Assets)
            {
                using var stream = typeof(Server).Assembly.GetManifestResourceStream(asset)!;
                using var bytes = new MemoryStream();
                stream.CopyTo(bytes);
                Write(Path.Combine(dir, asset), bytes.ToArray());
            }
            return new Exported(dir, pages.Count, json.Count, Server.Assets.Count, [.. absent.Values.Distinct().Order(StringComparer.Ordinal)]);
        }
        finally { await app.StopAsync(); }
    }

    /// <summary>The Try an address is a page of, or null when it is another kind of page.</summary>
    static string? TryOf(string address, string home) =>
        address.StartsWith(home + "/try/", StringComparison.Ordinal) ? Uri.UnescapeDataString(address[(home.Length + 5)..].Split('/', '?')[0]) : null;

    static void Write(string file, byte[] bytes)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllBytes(file, bytes);
    }

    /// <summary>An address as the crawl keys it: path and query, and the fragment apart.</summary>
    static (string Page, string Fragment) Address(Uri uri) => (uri.AbsolutePath + uri.Query, uri.Fragment);

    /// <summary>
    /// Where a link on a page leads, when it leads to something the folder holds: a page of this exam, or an asset. A
    /// link within the page, one to another site, and the link to the list of exams are left as they are. Anything else
    /// on this site (another exam, sign-in) has no place in an export of one exam, and stops it.
    /// </summary>
    static (string Page, string Fragment, bool Asset)? Inside(string from, string link, string home, Uri site)
    {
        if (link.Length == 0 || link[0] == '#' || link.StartsWith("data:", StringComparison.Ordinal) || link.StartsWith("mailto:", StringComparison.Ordinal)) return null;
        var uri = new Uri(new Uri(site, from), link);
        if (uri.Host != site.Host || uri.Port != site.Port) return null;
        var (page, fragment) = Address(uri);
        if (uri.AbsolutePath == "/") return null;
        if (uri.AbsolutePath.StartsWith("/assets/", StringComparison.Ordinal)) return (uri.AbsolutePath, fragment, true);
        if (uri.AbsolutePath == home || uri.AbsolutePath.StartsWith(home + "/", StringComparison.Ordinal)) return (page, fragment, false);
        throw new InvalidOperationException($"{from} links to {link}, which is outside the exam: an export holds one exam's pages and nothing else of the site");
    }

    /// <summary>
    /// The file an address is written to, relative to the folder: the exam's page is index.html at the top, a page
    /// under it a directory per segment, and a query string one more directory, named from its parameters in the order
    /// of their names. A name is kept to letters, digits, dot, dash and underscore, which every host serves as written;
    /// one that had anything else carries a few characters of its hash, so two addresses never share a file.
    /// </summary>
    internal static string FileOf(string address, string home)
    {
        var (path, query) = address.IndexOf('?') is var at and >= 0 ? (address[..at], address[(at + 1)..]) : (address, "");
        var parts = path[home.Length..].Split('/', StringSplitOptions.RemoveEmptyEntries).Select(Uri.UnescapeDataString).Select(Name).ToList();
        if (query.Length > 0)
            parts.Add(Name(string.Join(".", query.Split('&', StringSplitOptions.RemoveEmptyEntries).Select(Uri.UnescapeDataString).Order(StringComparer.Ordinal))));
        return string.Join("/", [.. parts, "index.html"]);
    }

    static string JsonOf(string address, string home) => FileOf(address, home)[..^"html".Length] + "json";

    static string Name(string text)
    {
        var safe = Regex.Replace(text, "[^A-Za-z0-9._-]", "-").Trim('.');
        return safe == text && safe.Length is > 0 and <= 80 ? safe
            : (safe.Length > 60 ? safe[..60] : safe) + "-" + Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(text)))[..6];
    }

    static string Relative(string fromFile, string toFile) =>
        Path.GetRelativePath(Path.GetDirectoryName(Path.Combine("/x", fromFile))!, Path.Combine("/x", toFile)).Replace('\\', '/');
}
