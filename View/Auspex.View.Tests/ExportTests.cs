using System.Net;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace Auspex.View.View.Tests;

/// <summary>
/// The static export (project/plans/static-export.md): one exam's pages as a folder of files. Every link in every file
/// leads to a file in the folder, relative and with no query string, so the folder works under any path of a server
/// that serves only files; the exam's JSON is the served viewer's; and nothing of the rest of the site is in it.
/// </summary>
public class ExportTests(AnswersBank bank) : IClassFixture<AnswersBank>
{
    const string Exam = AnswersBank.Exam;

    [Fact]
    public async Task TheFolder_HoldsEveryPageOfTheExam_AndEveryLinkLeadsToAFileInIt()
    {
        var dir = Directory.CreateTempSubdirectory("auspex-export-").FullName;
        try
        {
            var made = await Export.Run(bank.Root, Exam, dir);
            var pages = Directory.GetFiles(dir, "index.html", SearchOption.AllDirectories);
            Assert.Equal(made.Pages, pages.Length);
            Assert.True(File.Exists(Path.Combine(dir, "index.html")));

            // A page of each kind is there: a configuration, a stage of every try, coverage, and a comparison of every pair ticked.
            Assert.All(bank.Tries.Values, id => Assert.True(Directory.Exists(Path.Combine(dir, "try", id)), id));
            Assert.NotEmpty(Directory.GetDirectories(Path.Combine(dir, "configuration")));
            var exam = File.ReadAllText(Path.Combine(dir, "index.html"));
            var pairs = JsonNode.Parse(WebUtility.HtmlDecode(Regex.Match(exam, "data-pairs=\"([^\"]*)\"").Groups[1].Value))!.AsObject();
            Assert.Contains("shipped\nrewritten", pairs.Select(p => p.Key));
            Assert.All(pairs, p => Assert.True(File.Exists(Path.Combine(dir, p.Value!.GetValue<string>())), p.Key));

            foreach (var page in pages)
            {
                var html = File.ReadAllText(page);
                foreach (Match m in Regex.Matches(html, "\\b(?:href|src|data-url)=\"([^\"]*)\""))
                {
                    var link = WebUtility.HtmlDecode(m.Groups[1].Value);
                    if (link.Length == 0 || link[0] == '#' || link.StartsWith("data:", StringComparison.Ordinal) || link.StartsWith("https://", StringComparison.Ordinal)) continue;
                    Assert.False(link.StartsWith('/') || link.Contains('?') || link.Contains("://"), $"{Path.GetRelativePath(dir, page)}: {link}");
                    var target = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(page)!, link.Split('#')[0]));
                    Assert.True(target.StartsWith(dir, StringComparison.Ordinal) && File.Exists(target), $"{Path.GetRelativePath(dir, page)}: {link} leads nowhere");
                }
                // What needs a server is not offered: the list of exams, sign-in, a token.
                Assert.DoesNotContain("sign-in", html);
                Assert.DoesNotContain("data-t=", html);
            }
            // A stylesheet's own addresses are relative too, or the fonts would be asked of the host's root.
            Assert.DoesNotContain("url(/", File.ReadAllText(Path.Combine(dir, "assets", "one.css")));

            // The exam's JSON is the one the served viewer answers.
            var (app, url) = await Server.Start(bank.Root, 0, open: true, local: true);
            try
            {
                using var client = new HttpClient();
                var served = JsonNode.Parse(await client.GetStringAsync(new Uri(new Uri(url), $"/{Exam}?format=json")))!.AsObject();
                var filed = JsonNode.Parse(File.ReadAllText(Path.Combine(dir, "index.json")))!.AsObject();
                foreach (var answer in new[] { served, filed }) answer.Remove("built_from");
                Assert.Equal(served["configurations"]!.ToJsonString(), filed["configurations"]!.ToJsonString());
            }
            finally { await app.StopAsync(); }
        }
        finally { Directory.Delete(dir, true); }
    }

    /// <summary>`publish` leaves a Try made from uncommitted files out, and an author may have cited it.</summary>
    [Fact]
    public async Task ALinkToATryTheRootDoesNotHold_IsLeftAsText_AndAnyOtherDeadLinkStopsTheExport()
    {
        var temp = Directory.CreateTempSubdirectory("auspex-export-").FullName;
        try
        {
            var root = Path.Combine(temp, "root");
            foreach (var file in Directory.EnumerateFiles(bank.Root, "*", SearchOption.AllDirectories).Where(f => !Path.GetRelativePath(bank.Root, f).StartsWith(".git", StringComparison.Ordinal)))
            {
                var to = Path.Combine(root, Path.GetRelativePath(bank.Root, file));
                Directory.CreateDirectory(Path.GetDirectoryName(to)!);
                File.Copy(file, to);
            }
            void Analysis(string text) => File.WriteAllText(Path.Combine(root, "exams", Exam, "analysis.md"), text);

            Analysis($"Seen in [a try left at home](/{Exam}/try/20260101-0000-gone/note#s3).");
            var made = await Export.Run(root, Exam, Path.Combine(temp, "one"));
            Assert.Equal(["20260101-0000-gone"], made.Absent);
            var pages = Directory.GetFiles(Path.Combine(temp, "one"), "index.html", SearchOption.AllDirectories).Select(File.ReadAllText).ToList();
            Assert.Contains(pages, html => html.Contains("a try left at home</span>"));
            Assert.All(pages, html => Assert.DoesNotContain("20260101-0000-gone", html));

            Analysis($"Seen in [a page there is none of](/{Exam}/nowhere).");
            Assert.Contains("lead nowhere", (await Assert.ThrowsAsync<InvalidOperationException>(() => Export.Run(root, Exam, Path.Combine(temp, "two")))).Message);
        }
        finally { Directory.Delete(temp, true); }
    }

    [Fact]
    public async Task AFolderThatHoldsSomething_OrAnExamTheRootLacks_IsRefused()
    {
        var dir = Directory.CreateTempSubdirectory("auspex-export-").FullName;
        try
        {
            Assert.Contains("no exam named", (await Assert.ThrowsAsync<InvalidOperationException>(() => Export.Run(bank.Root, "no-such-exam", dir))).Message);
            File.WriteAllText(Path.Combine(dir, "kept.txt"), "mine");
            Assert.Contains("not empty", (await Assert.ThrowsAsync<InvalidOperationException>(() => Export.Run(bank.Root, Exam, dir))).Message);
            Assert.Equal(["kept.txt"], Directory.GetFileSystemEntries(dir).Select(Path.GetFileName));
        }
        finally { Directory.Delete(dir, true); }
    }
}
