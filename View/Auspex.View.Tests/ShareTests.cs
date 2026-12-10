using System.Net;
using System.Text.Json.Nodes;
using static Auspex.View.View.Tests.SignInTests;

namespace Auspex.View.View.Tests;

/// <summary>
/// Share by link, steps 1 and 2 (project/plans/share-link.md): a page's JSON is Auspex's own answer, the one the CLI
/// gives, through the same gate as the page; and an exam's pages carry a Share button, except where the link would need
/// a key, which is not built yet.
/// </summary>
public class ShareTests(AnswersBank bank) : IClassFixture<AnswersBank>
{
    const string Exam = AnswersBank.Exam;

    /// <summary>An answer with the moment it was asked taken out, so two askings of the same bank compare equal.</summary>
    static string Timeless(string json)
    {
        var node = JsonNode.Parse(json)!.AsObject();
        node.Remove("as_of");
        // The answer's own address ends in the minute it was asked, which the two askings may straddle.
        return System.Text.RegularExpressions.Regex.Replace(node.ToJsonString(), "as_of=[^&\"]*", "as_of=");
    }

    static async Task<HttpResponseMessage> Get(HttpClient client, string url, HttpStatusCode expected = HttpStatusCode.OK)
    {
        var response = await client.GetAsync(url);
        Assert.Equal(expected, response.StatusCode);
        return response;
    }

    [Fact]
    public async Task ThePagesJson_IsTheAnswerTheCliGives()
    {
        var (app, at) = await Server.Start(bank.Root, 0, open: true);
        var url = Here(at);
        try
        {
            using var client = Client();
            var compare = await Get(client, $"{url}/{Exam}/compare?configuration=rewritten&format=json");
            Assert.Equal("application/json", compare.Content.Headers.ContentType!.MediaType);
            Assert.Equal(Timeless(bank.Cli("compare", Exam, "rewritten")), Timeless(await compare.Content.ReadAsStringAsync()));

            var coverage = await (await Get(client, $"{url}/{Exam}/coverage?format=json")).Content.ReadAsStringAsync();
            Assert.Equal(Timeless(bank.Cli("coverage", Exam)), Timeless(coverage));

            var stats = JsonNode.Parse(await (await Get(client, $"{url}/{Exam}?format=json")).Content.ReadAsStringAsync())!;
            Assert.Equal("configurations/3", (string?)stats["schema"]);
            Assert.Equal(Exam, (string?)stats["exam"]);
            Assert.Contains(stats["configurations"]!.AsArray(), c => (string?)c!["name"] == "rewritten");

            // Kept by the page cache, the second asking is still JSON, and the page at the same path still a page.
            Assert.Equal("application/json", (await Get(client, $"{url}/{Exam}?format=json")).Content.Headers.ContentType!.MediaType);
            Assert.Equal("text/html", (await Get(client, $"{url}/{Exam}")).Content.Headers.ContentType!.MediaType);
        }
        finally { await app.StopAsync(); }
    }

    [Fact]
    public async Task APageWithNoJsonForm_SaysWhereTheExamsIs_AndAQuestionAuspexRefusesIsItsWords()
    {
        var (app, at) = await Server.Start(bank.Root, 0, open: true);
        var url = Here(at);
        try
        {
            using var client = Client();
            var configuration = await Get(client, $"{url}/{Exam}/configuration/rewritten?format=json", HttpStatusCode.NotFound);
            Assert.Contains($"/{Exam}?format=json", await configuration.Content.ReadAsStringAsync());
            var tryPage = await Get(client, $"{url}/{Exam}/try/{bank.Tries.Values.First()}?format=json", HttpStatusCode.NotFound);
            Assert.Contains("no JSON form yet", await tryPage.Content.ReadAsStringAsync());

            var refused = await Get(client, $"{url}/{Exam}/compare?configuration=nope&against=shipped&format=json", HttpStatusCode.UnprocessableEntity);
            Assert.Contains("not a configuration of exam", await refused.Content.ReadAsStringAsync());
        }
        finally { await app.StopAsync(); }
    }

    [Fact]
    public async Task AnExamsPages_CarryShare_TheExamsJsonOrTheirOwn()
    {
        var (app, at) = await Server.Start(bank.Root, 0, open: true);
        var url = Here(at);
        try
        {
            using var client = Client();
            Assert.Contains($"id=\"share\" size=\"small\" appearance=\"outlined\" data-url=\"/{Exam}\"", await client.GetStringAsync($"{url}/{Exam}"));
            Assert.Contains($"data-url=\"/{Exam}\"", await client.GetStringAsync($"{url}/{Exam}/configuration/rewritten"));
            // A comparison and coverage have JSON of their own: the button copies the page's own address.
            Assert.Contains("data-url=\"\" data-what=\"this comparison\"", await client.GetStringAsync($"{url}/{Exam}/compare?configuration=rewritten"));
            Assert.Contains("data-url=\"\" data-what=\"where this exam has tries\"", await client.GetStringAsync($"{url}/{Exam}/coverage"));
            Assert.Contains("<wa-toast id=\"toast\"", await client.GetStringAsync($"{url}/{Exam}"));
            // The index belongs to no exam, and published, a link carries no token.
            Assert.DoesNotContain("id=\"share\"", await client.GetStringAsync(url + "/"));
            Assert.DoesNotContain("data-t=", await client.GetStringAsync($"{url}/{Exam}"));
        }
        finally { await app.StopAsync(); }
    }

    [Fact]
    public async Task RunLocally_TheLinkCarriesTheToken_AndAnAgentWithNoCookieReadsIt()
    {
        var (app, url) = await Server.Start(bank.Root, 0);
        try
        {
            var token = url.Split("?t=")[1];
            var root = url.Split("/?t=")[0];
            using var browser = new HttpClient(new HttpClientHandler { CookieContainer = new CookieContainer() });
            await browser.GetAsync(url);
            Assert.Contains($"data-t=\"{token}\"", await browser.GetStringAsync($"{root}/{Exam}"));

            using var agent = Client();
            var json = await Get(agent, $"{root}/{Exam}?format=json&t={token}");
            Assert.Equal("application/json", json.Content.Headers.ContentType!.MediaType);
            // Without the token, or with the token and no ?format=json, nothing is answered in place.
            await Get(agent, $"{root}/{Exam}?format=json", HttpStatusCode.Forbidden);
            await Get(agent, $"{root}/{Exam}?t={token}", HttpStatusCode.Redirect);
        }
        finally { await app.StopAsync(); }
    }

    [Fact]
    public async Task UnderSignIn_APublicExamIsShared_APrivateOneIsNot_AndItsJsonIsBehindTheSameGate()
    {
        var settings = new SignIn("client-id", "client-secret", "example.org");
        foreach (var isPublic in new[] { true, false })
        {
            var (app, at) = await Server.Start(bank.Root, 0, signIn: settings, publicExams: isPublic ? new HashSet<string> { Exam } : new HashSet<string>());
            var url = Here(at);
            try
            {
                using var signedIn = Client(Cookie(app, "someone@example.org"));
                var page = await signedIn.GetStringAsync($"{url}/{Exam}");
                Assert.Equal(isPublic, page.Contains("id=\"share\""));
                Assert.Contains("</nav>", page);
                Assert.Equal(HttpStatusCode.OK, (await signedIn.GetAsync($"{url}/{Exam}?format=json")).StatusCode);

                using var anonymous = Client();
                var json = await anonymous.GetAsync($"{url}/{Exam}?format=json");
                Assert.Equal(isPublic ? HttpStatusCode.OK : HttpStatusCode.Redirect, json.StatusCode);
            }
            finally { await app.StopAsync(); }
        }
    }
}
