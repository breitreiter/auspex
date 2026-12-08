using System.Net;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace Auspex.View.View.Tests;

/// <summary>
/// The pages of an exam, over a bank auspex made: the exam, a configuration, a comparison and a try under
/// its own id. What a page says is held against what `auspex compare` and `auspex coverage` answer, since the pages
/// exist so that a number an agent quoted can be opened and found to be the same.
/// </summary>
public class AnswerPagesTests(AnswersBank bank) : IClassFixture<AnswersBank>
{
    async Task<string> Get(string pathAndQuery, HttpStatusCode expected = HttpStatusCode.OK)
    {
        var (app, url) = await Server.Start(bank.Root, 0);
        try
        {
            using var client = new HttpClient(new HttpClientHandler { CookieContainer = new CookieContainer(), AllowAutoRedirect = true });
            await client.GetAsync(url);
            var response = await client.GetAsync(new Uri(new Uri(url), pathAndQuery));
            Assert.Equal(expected, response.StatusCode);
            return await response.Content.ReadAsStringAsync();
        }
        finally { await app.StopAsync(); }
    }

    /// <summary>A page as its words, the markup dropped and runs of space made one.</summary>
    static string Text(string html) => Regex.Replace(WebUtility.HtmlDecode(Regex.Replace(html, "<[^>]+>", " ")), @"\s+", " ");

    const string Exam = AnswersBank.Exam;

    [Fact]
    public async Task TheExamPage_IsItsConfigurations_EachWithWhatItWasMadeFromAndItsLabels_ItsPredictions_AndWhatTheExamIs()
    {
        var html = await Get($"/{Exam}");
        var page = Text(html);
        // Each section is a word of the vocabulary, and every configuration is a row, run or not, in one scenario at a time: the first unless asked.
        foreach (var heading in new[] { "Configurations", "Predictions", "Stages", "Checks", "How this is counted" }) Assert.Contains(heading, page);
        Assert.DoesNotContain("Axes", page);
        foreach (var name in new[] { "shipped", "rewritten", "terse-two" }) Assert.Contains($">{name}</a>", html);
        Assert.DoesNotContain(" in billing</a>", html);
        Assert.Contains($"<a class=\"tab tab-on\" href=\"/{Exam}?scenario=billing#configurations\" aria-current=\"page\"", html);
        Assert.Contains($"href=\"/{Exam}/configuration/rewritten?scenario=billing\"", html);
        Assert.Contains("Configurations 5", page);
        // Asked for another scenario, the same rows there; one the exam lacks is the first.
        var returns = await Get($"/{Exam}?scenario=returns");
        Assert.Contains($"<a class=\"tab tab-on\" href=\"/{Exam}?scenario=returns#configurations\"", returns);
        Assert.Contains($"href=\"/{Exam}/configuration/rewritten?scenario=returns\"", returns);
        Assert.DoesNotContain($"href=\"/{Exam}/configuration/rewritten?scenario=billing\"", returns);
        Assert.Contains("tab tab-on\" href=\"/" + Exam + "?scenario=billing", await Get($"/{Exam}?scenario=nowhere"));
        // Labels are a filter: each key with its values and how many configurations carry each, and each row says which it carries.
        Assert.Contains("<wa-button class=\"chip\" size=\"small\" appearance=\"outlined\" pill aria-pressed=\"false\" data-label=\"guide=rewritten\">rewritten <span class=\"dim num\">", html);
        Assert.Contains("data-labels=\"[&quot;guide=rewritten&quot;", html);
        // The stages are under the scenario they are asked in.
        Assert.Matches("<div class=\"row stage-in first\"><span class=\"strong\">billing</span>", html);
        Assert.Contains("no tries yet", page);
        // What it was made from and its labels follow the name; what it says in words is the name's title. Nothing is live.
        Assert.Contains("<span class=\"small dim nowrap\">from shipped</span>", html);
        Assert.Contains("<wa-badge class=\"tag tag-none\" appearance=\"outlined\">guide=rewritten</wa-badge>", html);
        Assert.Contains("title=\"from shipped; lays files over the checkout\"", html);
        Assert.DoesNotContain("light-live", html);
        // No verdict badge beside a name (the user, 2026-11-30): not on the index, not on the exam page, not on a
        // configuration's page. The comparison page says it; the exam page's cells colour a confirmed change.
        Assert.DoesNotContain("appearance=\"accent\"", await Get("/"));
        Assert.DoesNotContain("appearance=\"accent\"", await Get($"/{Exam}/configuration/rewritten"));
        Assert.DoesNotContain("appearance=\"accent\"", html);
        // What the exam is: each check with its role, and how its stages run.
        Assert.Contains("correctness", page);
        Assert.Contains("The agent starts every stage with a fresh context.", page);
        // Any two configurations with tries can be ticked and compared, the one made from the other going first; one with no try has no box.
        Assert.Contains("<wa-checkbox size=\"small\" data-pick=\"rewritten\" data-from=\"shipped\"", html);
        Assert.DoesNotContain("data-pick=\"terse-two\"", html);
        Assert.Contains($"<wa-button id=\"compare\" size=\"small\" appearance=\"outlined\" disabled data-to=\"/{Exam}/compare\">", html);
        // A read-only page: nothing on it submits anything, and the button only goes to another page.
        Assert.DoesNotContain("<form", html);
        Assert.DoesNotContain("<button", html);
    }

    [Fact]
    public async Task TheCoveragePage_IsEveryConfigurationInEveryScenario_AndSaysWhatToAskAnAgent()
    {
        var html = await Get($"/{Exam}/coverage");
        var page = Text(html);
        // Auspex's rows: five configurations in two scenarios, run or never run.
        var coverage = JsonNode.Parse(bank.Cli("coverage", Exam))!;
        Assert.Equal(10, coverage["configurations"]!.AsArray().Count);
        // A row a configuration and a column a scenario, each cell opening the configuration there.
        Assert.Matches(@"Configuration billing returns", page);
        Assert.Matches(@"rewritten vs shipped guide=rewritten .*?1 of 1 .*?1 of 1", page);
        Assert.Contains($"<a class=\"num\" href=\"/{Exam}/configuration/rewritten?scenario=returns\">1 of 1</a>", html);
        // Labels are inherited key by key.
        Assert.Matches(@"terse-two vs shipped guide=shipped length=short tone=terse .*?not run 0 of 1 .*?not run 0 of 1", page);
        Assert.Contains("The list knows only what exists.", page);
        // A configuration made from another is one link from its comparison, scenario by scenario.
        Assert.Contains($"href=\"/{Exam}/compare?configuration=rewritten&amp;against=shipped&amp;as_of=", html);
        // No finding of an agent's is on the page; it says what to ask one, and of what.
        Assert.Contains("This page shows what was measured, and no more.", page);
        Assert.Contains("auspex compare axes-answers rewritten", page);
    }

    [Fact]
    public async Task AComparisonsPage_ShowsTheNumbersAuspexAnswers_AtTheAddressItGave()
    {
        var answer = JsonNode.Parse(bank.Cli("compare", Exam, "rewritten"))!;
        var address = answer["address"]!.GetValue<string>();
        var html = await Get(address);
        var page = Text(html);

        // Made in two scenarios, it is the page of every scenario, each a link to the page of that one.
        Assert.Contains("comparison · every scenario", page);
        Assert.Contains(Regex.Replace(answer["sentence"]!.GetValue<string>(), @"\s+", " "), page);
        Assert.Contains($"As it stood at {answer["as_of"]!.GetValue<string>()}", page);
        Assert.Contains("scenario=billing", html);
        // Each try behind a number is on the page with what it held, linked to its own page.
        foreach (var cell in answer["cells"]!.AsArray().Where(c => c!["state"]!.GetValue<string>() == "compared"))
            foreach (var side in new[] { "configuration", "against" })
                foreach (var t in cell![side]!["tries"]!.AsArray())
                    Assert.Contains($"href=\"/{Exam}/try/{t!["id"]!.GetValue<string>()}\" title=\"{t["id"]!.GetValue<string>()}, made {t["made"]!.GetValue<string>()}\">{t["held"]}/{t["of"]}</a>", html);
        Assert.Contains("this many tries cannot confirm anything", page);

        // Pinned before any try was made, it shows that time's nothing, and what it is now beside it.
        var earlier = Text(await Get($"/{Exam}/compare?configuration=rewritten&against=shipped&as_of=2020-01-01"));
        Assert.Contains("As it stood at 2020-01-01T23:59Z", earlier);
        Assert.Contains("4 tries have been made in these configurations since", earlier);
        Assert.Contains("nothing to compare yet", earlier);

        // With no second name, a configuration is compared with the one it was made from; any two may be named.
        Assert.Contains("rewritten vs shipped", Text(await Get($"/{Exam}/compare?configuration=rewritten")));
        Assert.Contains("long vs rewritten", Text(await Get($"/{Exam}/compare?configuration=long&against=rewritten")));
        // What auspex refuses, the page says in auspex's words.
        Assert.Contains("not a configuration of exam", Text(await Get($"/{Exam}/compare?configuration=nope&against=shipped")));
        Assert.Contains("was made from nothing", Text(await Get($"/{Exam}/compare?configuration=shipped")));
        Assert.Contains("is not a scenario of this exam", Text(await Get($"/{Exam}/compare?configuration=rewritten&scenario=nowhere")));
    }

    [Fact]
    public async Task ARetiredConfiguration_LeavesTheMainLists_AndKeepsItsPageAndItsReason()
    {
        bank.Cli("retire", Exam, "long", "--reason", "nobody ships the long prompt");
        try
        {
            var exam = await Get($"/{Exam}");
            // Out of the rows, and under a count that opens the retired ones with their reasons.
            var (rows, retired) = (exam[..exam.IndexOf("<wa-details id=\"retired\"")], exam[exam.IndexOf("<wa-details id=\"retired\"")..]);
            Assert.DoesNotContain(">long</a>", rows);
            Assert.Contains(">rewritten</a>", rows);
            Assert.Contains("summary=\"1 retired\"", retired);
            Assert.Contains(">long</a>", retired);
            Assert.Contains("nobody ships the long prompt", retired);

            var index = await Get("/");
            Assert.DoesNotContain(">long</a>", index);
            Assert.Contains($"href=\"/{Exam}#retired\">1 retired</a>", index);

            var own = Text(await Get($"/{Exam}/configuration/long"));
            Assert.Contains("Retired", own);
            Assert.Contains("nobody ships the long prompt", own);
        }
        finally { bank.Cli("retire", Exam, "long", "--bring-back"); }
        Assert.DoesNotContain("retired", await Get("/"));
    }

    [Fact]
    public async Task TheIndex_IsEachExam_WithItsConfigurations_AndNoVerdictBesideAName()
    {
        var html = await Get("/");
        var page = Text(html);
        Assert.Contains($"href=\"/{Exam}\"", html);
        // A configuration once, however many scenarios it runs in.
        foreach (var name in new[] { "shipped", "rewritten" }) Assert.Single(System.Text.RegularExpressions.Regex.Matches(html, $">{name}</a>"));
        Assert.DoesNotContain("light-live", html);
        Assert.Contains("2 scenarios", page);
        Assert.DoesNotContain(" vs shipped", page);
        Assert.Contains("The one tried most recently is first.", page);
        Assert.DoesNotContain("<form", html);
    }

    [Fact]
    public async Task AComparisonInOneScenario_IsXVsY_TheSubjectFirst_WithAuspexsNumbers()
    {
        foreach (var scenario in AnswersBank.Scenarios)
        {
            var answer = JsonNode.Parse(bank.Cli("compare", Exam, "rewritten", "shipped", "--scenario", scenario))!;
            var cell = Assert.Single(answer["cells"]!.AsArray());
            Assert.Equal("compared", cell!["state"]!.GetValue<string>());
            // The address auspex gave names the scenario, and opens the designed page of that one.
            var html = await Get(answer["address"]!.GetValue<string>());
            var page = Text(html);
            Assert.Contains("rewritten vs shipped", page);
            Assert.Contains($"Scenario {scenario}", page);
            Assert.Contains("Differs in lays", page);
            foreach (var heading in new[] { "Tries", "Checks", "Stages", "Friction", "How this is counted" }) Assert.Contains(heading, page);
            Assert.Contains("Every number and direction describes rewritten, the name before vs.", page);
            // Each check auspex compared is a row, with the rate auspex gives.
            foreach (var check in cell["by_check"]!.AsArray())
                Assert.Contains($"title=\"{check!["held"]} of {check["asked"]}\"", html);
            Assert.DoesNotContain("<form", html);
            // Every scenario of the same comparison is one link away, with auspex's reading of them as one.
            Assert.Contains("scenarios=all", html);
            Assert.Contains("comparison · every scenario", Text(await Get($"/{Exam}/compare?configuration=rewritten&against=shipped&scenarios=all")));
        }
    }

    [Fact]
    public async Task AConfigurationsPage_SaysWhatItIsMadeOf_AndListsItsTries()
    {
        // By its name and the scenario beside it; the name alone is the configuration in the first scenario, and
        // name@scenario, as a file names a unit, is sent to the same page.
        var html = await Get($"/{Exam}/configuration/rewritten?scenario=returns");
        var page = Text(html);
        Assert.Equal(page, Text(await Get($"/{Exam}/configuration/rewritten@returns")));
        Assert.Contains("rewritten in returns", page);
        // Its scenarios are tabs, each the same configuration there.
        Assert.Contains($"<a class=\"tab tab-on\" href=\"/{Exam}/configuration/rewritten?scenario=returns\"", html);
        Assert.Contains($"<a class=\"tab\" href=\"/{Exam}/configuration/rewritten?scenario=billing\"", html);
        Assert.Contains("the guide rewritten: read note.txt first", page);
        Assert.Contains("files from values/prompt/rewritten", page);
        Assert.Contains("files from values/prompt/shipped", page);   // the link of its chain it was made from
        Assert.Contains("What one changes is its author's account, not auspex's finding.", page);
        Assert.Contains("guide=rewritten", page);
        Assert.Contains("vs shipped", page);
        // The sections the canvas drew, each a word of the vocabulary, and each try's stages as squares that open a stage.
        foreach (var heading in new[] { "Predictions", "Stages", "Checks", "Friction", "Tries", "Made of" }) Assert.Contains(heading, page);
        Assert.Matches($"<a class=\"sq sq-(right|wrong)\" href=\"/{Exam}/try/{bank.Tries["rewritten@returns"]}/", html);
        Assert.DoesNotContain("<form", html);
        Assert.Contains(bank.Tries["rewritten@returns"], page);
        Assert.DoesNotContain(bank.Tries["rewritten@billing"], page);
        Assert.DoesNotContain(bank.Tries["shipped@returns"], page);
        Assert.Contains(bank.Tries["rewritten@billing"], Text(await Get($"/{Exam}/configuration/rewritten")));

        var gone = Text(await Get($"/{Exam}/configuration/{Uri.EscapeDataString("prompt=gone,tone=plain")}"));
        Assert.Contains("Not a configuration of this exam now.", gone);
    }

    [Fact]
    public async Task ATry_IsAddressedByItsOwnId_AndItsStageShowsEachVerdictByRole()
    {
        var id = bank.Tries["rewritten@billing"];
        var stage = await Get($"/{Exam}/try/{id}");   // the try alone goes to its first stage
        Assert.Contains($"href=\"/{Exam}/configuration/", stage);

        // Every verdict of the stage is a row with its own address, under the role auspex graded it in, in auspex's words for the outcome.
        var page = Text(stage);
        Assert.Contains("rewritten in billing", page);
        Assert.Contains("correctness", page);
        Assert.Matches("id=\"check-[^\"]+\"", stage);
        Assert.Matches("did not hold|held", page);
        // What to read is an address, not a script: the prompt and the files are the same page asked another way.
        Assert.Contains($"/{Exam}/try/{id}/billing-question?show=prompt", stage);
        Assert.DoesNotContain("<form", stage);

        await Get($"/{Exam}/try/no-such-try", HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task APracticeTry_IsListedOnItsOwnPage_InNoNumber_AndItsStagesOpen()
    {
        var exam = await Get($"/{Exam}");
        Assert.Contains($"href=\"/{Exam}/practice\">1 practice try</a>", exam);
        var practice = await Get($"/{Exam}/practice");
        Assert.Contains($"/{Exam}/try/{bank.Practice}", practice);
        Assert.DoesNotContain(bank.Tries["shipped@billing"], practice);
        // Its stage opens like any try's, though no configuration counts it.
        var stage = Text(await Get($"/{Exam}/try/{bank.Practice}"));
        Assert.Contains("correctness", stage);
    }
}
