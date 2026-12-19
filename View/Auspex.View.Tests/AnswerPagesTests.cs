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
    public async Task AQuoteAnAnalysisCites_IsMarkedInTheStepItPointsAt()
    {
        var file = Path.Combine(bank.Root, "exams", Exam, "analysis.md");
        var id = bank.Tries["rewritten@billing"];
        var stageDir = Directory.GetDirectories(Path.Combine(bank.Root, "bank", Exam, "tries", id, "stages")).Order().First();
        var stage = Path.GetFileName(stageDir)[(Path.GetFileName(stageDir).IndexOf('-') + 1)..];
        var step = JsonNode.Parse(File.ReadAllText(Path.Combine(stageDir, "trajectory.json")))!["steps"]!.AsArray()
            .First(s => (string?)s!["source"] == "agent" && ((string?)s["message"])?.Trim().Length > 0)!;
        var said = ((string)step["message"]!).Trim();
        Assert.DoesNotContain("<mark>", await Get($"/{Exam}/try/{id}/{stage}"));
        try
        {
            File.WriteAllText(file, $"The agent says [\"{said}\"](/{Exam}/try/{id}/{stage}#s{step["step_id"]}), and [here](/{Exam}/try/{id}/{stage}#s{step["step_id"]}) is a link that quotes nothing.\n");
            Assert.Contains($"<mark>{System.Net.WebUtility.HtmlEncode(said)}</mark>", await Get($"/{Exam}/try/{id}/{stage}"));
        }
        finally { File.Delete(file); }
    }

    [Fact]
    public async Task AnAnalysis_IsShownAsItsWritersAccount_WithItsByline_AndItsCitations()
    {
        // An exam with none shows nothing about one.
        Assert.DoesNotContain("id=\"analysis\"", await Get($"/{Exam}"));

        var (file, stamp) = (Path.Combine(bank.Root, "exams", Exam, "analysis.md"), Path.Combine(bank.Root, "exams", Exam, "analysis.json"));
        var id = bank.Tries["rewritten@billing"];
        try
        {
            File.WriteAllText(file, $"The rewritten guide is [better here, worse there](/{Exam}/compare?configuration=rewritten).\n\n## One try\n\n[This one](/{Exam}/try/{id}), and <b>no markup</b> of the writer's own.\n\n| a | b |\n|---|---|\n| 1 | 2 |\n");
            Assert.Contains("Not stamped: nothing here has been checked", Text(await Get($"/{Exam}")));

            bank.Cli("analysis", Exam, "--stamp", "--by", "Test Harness, test-model", "--with", "Ada");
            var html = await Get($"/{Exam}");
            var page = Text(html);
            Assert.Matches(@"Co-written by Test Harness, test-model and Ada on \d{1,2} [A-Z][a-z]{2} \d{4}\.", page);
            Assert.DoesNotContain("Auspex checked that every link", page);
            // Each citation is marked as one and leads where the address says; raw HTML is text, a table is a table.
            Assert.Contains($"<a href=\"/{Exam}/compare?configuration=rewritten\" class=\"cite\" title=\"Cites a comparison of two configurations\">", html);
            Assert.Contains($"<a href=\"/{Exam}/try/{id}\" class=\"cite\" title=\"Cites a try\">", html);
            Assert.Contains("&lt;b&gt;no markup&lt;/b&gt;", html);
            Assert.Contains("<table>", html);
            // It is a section of the exam's page, and has no page of its own.
            Assert.Contains("<section class=\"sec\" id=\"analysis\"", html);
            await Get($"/{Exam}/analysis", HttpStatusCode.NotFound);

            // What moved since the stamp is for the writer, never shown to a reader: the citation reads as it did.
            var pinned = JsonNode.Parse(File.ReadAllText(stamp))!;
            pinned["comparisons"]![0]!["verdict"] = "worse";
            File.WriteAllText(stamp, pinned.ToJsonString());
            File.AppendAllText(file, "\nA line added after the stamp.\n");
            html = await Get($"/{Exam}");
            Assert.Contains($"<a href=\"/{Exam}/compare?configuration=rewritten\" class=\"cite\" title=\"Cites a comparison of two configurations\">", html);
            foreach (var said in new[] { "when written", "Moved since", "Edited since", "Reads differently" }) Assert.DoesNotContain(said, Text(html));
        }
        finally
        {
            File.Delete(file);
            File.Delete(stamp);
        }
    }

    [Fact]
    public async Task TheExamPage_IsItsScenarios_ItsConfigurationsAgainstTheBaseline_ItsPredictions_AndWhatTheExamIs()
    {
        var html = await Get($"/{Exam}");
        var page = Text(html);
        // Each section is a word of the vocabulary, and every configuration is a row, run or not: over every scenario unless one is asked (rule 5 of plans/reading-across-scenarios.md).
        foreach (var heading in new[] { "Scenarios", "Configurations", "Predictions", "Stages", "Checks" }) Assert.Contains(heading, page);
        Assert.DoesNotContain("Axes", page);
        foreach (var name in new[] { "shipped", "rewritten", "terse-two" }) Assert.Contains($">{name}</a>", html);
        Assert.DoesNotContain(" in billing</a>", html);
        Assert.Contains($"href=\"/{Exam}/configuration/rewritten\"", html);
        Assert.Contains("Configurations 5", page);
        // Every scenario is the first choice: a row is a configuration's tries that passed and the one reading across the scenarios, with how they point. No time.
        Assert.Contains("<span class=\"dim regular\">Scenario</span> All 2 scenarios</wa-button>", html);
        Assert.Contains($"<wa-dropdown-item value=\"all\" href=\"/{Exam}#configurations\">All 2 scenarios</wa-dropdown-item>", html);
        Assert.Contains("<span>Tries that passed</span>", html);
        Assert.DoesNotContain("<span>Time</span>", html);
        Assert.Matches(@"(higher|lower|fewer|more|no difference) in \d|in 2 of 2 scenarios", page);
        // The scenario is chosen in the bar over the table, each choice an address; asked for one, its rows; one the exam lacks is every scenario.
        Assert.Contains($"<wa-dropdown-item value=\"returns\" href=\"/{Exam}?scenario=returns#configurations\">returns</wa-dropdown-item>", html);
        var billing = await Get($"/{Exam}?scenario=billing");
        Assert.Contains("<span class=\"dim regular\">Scenario</span> billing</wa-button>", billing);
        Assert.Contains($"href=\"/{Exam}/configuration/rewritten?scenario=billing\"", billing);
        // One scenario among two only describes (rule 2): a plain direction, never confirmed or an assessment.
        Assert.Matches("<span class=\"tip\" id=\"tip\\d+\" tabindex=\"0\">(higher|lower|more|fewer|no difference)</span><wa-tooltip for=\"tip\\d+\">Every rewritten try was compared with every shipped try, ", billing);
        var returns = await Get($"/{Exam}?scenario=returns");
        Assert.Contains("<span class=\"dim regular\">Scenario</span> returns</wa-button>", returns);
        Assert.Contains($"href=\"/{Exam}/configuration/rewritten?scenario=returns\"", returns);
        Assert.DoesNotContain($"href=\"/{Exam}/configuration/rewritten?scenario=billing\"", returns);
        Assert.Contains("<span class=\"dim regular\">Scenario</span> All 2 scenarios</wa-button>", await Get($"/{Exam}?scenario=nowhere"));
        // Labels are a filter in the same bar: each key with its values and how many configurations carry each, and each row says which it carries.
        Assert.Contains("<wa-dropdown class=\"by-label\" data-key=\"guide\">", html);
        Assert.Contains("<wa-dropdown-item type=\"checkbox\" value=\"guide=rewritten\">rewritten <span class=\"dim num\">", html);
        Assert.Contains("data-labels=\"[&quot;guide=rewritten&quot;", html);
        // What each scenario is, once; and the stages under the scenario they are asked in.
        Assert.Contains("<div class=\"row scenarios first\"><span class=\"strong\">billing</span>", html);
        Assert.Contains("<div class=\"row stage-in first\"><span><span class=\"strong\">billing</span> <span class=\"soft\">scenario</span>", html);
        // The baseline is named at the top and is the first row; every other row is measured against it, in one word with what it rests on a hover away.
        Assert.Contains("Baseline shipped", page);
        Assert.True(html.IndexOf("data-name=\"shipped\"", StringComparison.Ordinal) < html.IndexOf("data-name=\"rewritten\"", StringComparison.Ordinal));
        Assert.Contains("· baseline</span>", html);
        Assert.Matches("<span class=\"tip[^\"]*\" id=\"tip\\d+\" tabindex=\"0\">(<svg class=\"mark\".*?</svg>)?(better|leans better|unclear|leans worse|worse|too few tries|too alike to tell)</span><wa-tooltip for=\"tip\\d+\">Every rewritten try was compared with every shipped try, ", html);
        Assert.Contains("not run yet", page);
        // A row is its name and its numbers: what it was made from and its labels are not on it; what it says in words is the name's title. Nothing is live.
        Assert.DoesNotContain("from shipped</span>", html);
        Assert.DoesNotContain("guide=rewritten</wa-badge>", html);
        Assert.Contains("title=\"nb on Mock; lays files over the checkout\"", html);
        Assert.DoesNotContain("light-live", html);
        // No verdict badge beside a name (the user, 2026-11-30): not on the index, not on the exam page, not on a configuration's page.
        Assert.DoesNotContain("appearance=\"accent\"", await Get("/"));
        Assert.DoesNotContain("appearance=\"accent\"", await Get($"/{Exam}/configuration/rewritten"));
        Assert.DoesNotContain("appearance=\"accent\"", html);
        // What the exam is: each check under what its role decides, with no badge for the role.
        // A role heads its checks as one word; what it decides is the heading's title, not text on the page.
        Assert.Contains("Correctness", page);
        Assert.DoesNotContain("Correctness checks decide", page);
        Assert.DoesNotContain("tag-live", html);
        // Every row has a box. Any two with tries can be ticked and compared, the baseline named on the others; one with no try has a box that says why it is disabled.
        Assert.Contains("<wa-checkbox size=\"small\" data-pick=\"rewritten\" data-from=\"shipped\"", html);
        Assert.DoesNotContain("data-pick=\"terse-two\"", html);
        Assert.Contains("<wa-checkbox size=\"small\" disabled aria-label=\"terse-two has no tries to compare\">", html);
        // Compare is never disabled: pressed with fewer than two ticked, it says to select two (page.js).
        Assert.Contains($"<wa-button id=\"compare\" size=\"small\" appearance=\"outlined\" data-to=\"/{Exam}/compare\">", html);
        // A read-only page: nothing on it submits anything, and the button only goes to another page.
        Assert.DoesNotContain("<form", html);
        Assert.DoesNotContain("<button", html);
    }

    [Fact]
    public async Task Coverage_HasNoPage_TheExamPageSaysWhatHasTries_AndStaleTriesHaveNone()
    {
        // The address `auspex coverage` used to open goes to the exam's page, where each row says its tries made against those wanted.
        var page = Text(await Get($"/{Exam}/coverage"));
        Assert.Contains("Configurations 5", page);
        Assert.Contains("not run yet", page);
        Assert.Matches(@"\d+ (try|tries) · baseline", page);
        // Stale tries are not counted and are on no page (the user, 2026-12-14): `auspex list` says them.
        Assert.DoesNotContain("Stale tries", page);
        await Get($"/{Exam}/stale", HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task AComparisonsPage_ShowsTheNumbersAuspexAnswers_AtTheAddressItGave()
    {
        var answer = JsonNode.Parse(bank.Cli("compare", Exam, "rewritten"))!;
        var address = answer["address"]!.GetValue<string>();
        var html = await Get(address);
        var page = Text(html);

        // Two columns: the configuration on the left and what it is measured against on the right, here the baseline, so a row reads as a sentence; the title follows the columns.
        Assert.Contains("comparison rewritten vs shipped", page);
        Assert.Contains("Baseline shipped", page);
        Assert.Contains($"As it stood at {answer["as_of"]!.GetValue<string>()}", page);
        Assert.Contains($"Confirmed differences {answer["confirmed_differences"]!["confirmed"]} of {answer["confirmed_differences"]!["of"]}", page);
        // Results, Scenarios, Checks: the one reading there is first, its word with the pairings behind it.
        foreach (var heading in new[] { "Results", "Scenarios", "Checks", "Tries that passed", "Checks held", "Tool calls", "Tokens read" }) Assert.Contains(heading, page);
        Assert.DoesNotContain("<span>Time</span>", html);
        var asOne = answer["read_as_one"]!["held"]!;
        Assert.Contains($"{asOne["pairings"]} {((int)asOne["pairings"]! == 1 ? "pair" : "pairs")} of tries, each within one scenario. The rewritten try was higher in {asOne["higher"]}, lower in {asOne["lower"]}", page);
        // A scenario's row describes (rule 2): a plain direction with its pairings, and each side's tries that passed one link away.
        foreach (var cell in answer["cells"]!.AsArray().Where(c => c!["state"]!.GetValue<string>() == "compared"))
        {
            var scenario = cell!["scenario"]!.GetValue<string>();
            Assert.Contains($"checks={scenario}#checks\">{scenario}</a>", html);
            Assert.Contains($"href=\"/{Exam}/configuration/rewritten?scenario={scenario}#tries\">{cell["passed"]!["passed"]} of {cell["passed"]!["tries"]}</a>", html);
            var held = cell["held"]!;
            Assert.Null(held["assessment"]);
            Assert.Contains($"{held["pairings"]} {((int)held["pairings"]! == 1 ? "pair" : "pairs")} of tries in this scenario. The rewritten try was higher in {held["higher"]}, lower in {held["lower"]}", page);
        }
        // Checks over every scenario, as counts, with in how many scenarios each way; one scenario picked, its counts alone.
        Assert.Contains("All 2 scenarios", page);
        foreach (var check in answer["by_check"]!.AsArray())
            Assert.Matches($"<span class=\"num\">{check!["held"]}/{check["asked"]}</span><span class=\"soft\">{check["direction"]!.GetValue<string>().Replace('_', ' ')}</span><span class=\"num\">{check["other_held"]}/{check["other_asked"]}</span>", html);
        var picked = await Get($"/{Exam}/compare?configuration=rewritten&checks=returns");
        Assert.Contains("<span class=\"dim regular\">Scenario</span> returns</wa-button>", picked);
        Assert.DoesNotContain("How this is counted", page);
        // A caution is a fact in the header, its sentence a hover away and never a paragraph on the page (rule 5).
        foreach (var caution in answer["cautions"]!.AsArray())
        {
            Assert.DoesNotContain(caution!["sentence"]!.GetValue<string>(), page);
            if (caution["kind"]!.GetValue<string>() is not ("too_few" or "other_comparisons" or "differs_in_several"))
                Assert.Contains($"title=\"{System.Net.WebUtility.HtmlEncode(caution["sentence"]!.GetValue<string>())}\">{System.Net.WebUtility.HtmlEncode(caution["fact"]!.GetValue<string>())}<", html);
        }

        // Pinned before any try was made, it shows that time's nothing, and what it is now is one link away.
        var earlier = Text(await Get($"/{Exam}/compare?configuration=rewritten&against=shipped&as_of=2020-01-01"));
        Assert.Contains("As it stood at 2020-01-01T23:59Z", earlier);
        Assert.Contains("4 tries have been made in these configurations since", earlier);
        Assert.Contains("not run yet", earlier);

        // With no second name, a configuration is compared with the exam's baseline; any two may be named, and then either may be read against the other.
        Assert.Contains("rewritten vs shipped", Text(await Get($"/{Exam}/compare?configuration=rewritten")));
        var named = Text(await Get($"/{Exam}/compare?configuration=long&against=rewritten"));
        Assert.Contains("long vs rewritten", named);
        Assert.Contains("Read it the other way: rewritten vs long", named);
        // What auspex refuses, the page says in auspex's words.
        Assert.Contains("not a configuration of exam", Text(await Get($"/{Exam}/compare?configuration=nope&against=shipped")));
        Assert.Contains("shipped is the baseline of exam", Text(await Get($"/{Exam}/compare?configuration=shipped")));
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
    public async Task AComparisonHeldToOneScenario_IsTheSamePage_WithThatScenarioAlone()
    {
        foreach (var scenario in AnswersBank.Scenarios)
        {
            var answer = JsonNode.Parse(bank.Cli("compare", Exam, "rewritten", "shipped", "--scenario", scenario))!;
            var cell = Assert.Single(answer["cells"]!.AsArray());
            Assert.Equal("compared", cell!["state"]!.GetValue<string>());
            // The address auspex gave names the scenario, and the page holds that one.
            var html = await Get(answer["address"]!.GetValue<string>());
            var page = Text(html);
            Assert.Contains("rewritten vs shipped", page);
            Assert.Contains($"Scenarios compared {scenario}", page);
            Assert.Contains("Differs in lays", page);
            foreach (var heading in new[] { "Results", "Checks held", "Tokens read" }) Assert.Contains(heading, page);
            // No quality check is asked in this exam, so the measure has no row.
            Assert.DoesNotContain("Quality checks held", page);
            Assert.DoesNotContain($"<span class=\"strong\">{AnswersBank.Scenarios.First(s => s != scenario)}</span>", html);
            // Each check is a row under its role, the configuration's count on the left and the baseline's on the right, a plain word between. Held to one scenario, the cell is the test.
            Assert.Contains("Correctness checks Times passed", page);
            Assert.NotNull(cell["held"]!["assessment"]);
            foreach (var check in cell["by_check"]!.AsArray())
                Assert.Matches($"<span class=\"num\">{check!["held"]}/{check["asked"]}</span><span class=\"soft\">(more|less|as) often</span><span class=\"num\">{check["other_held"]}/{check["other_asked"]}</span>", html);
            Assert.DoesNotContain("<form", html);
        }
    }

    [Fact]
    public async Task AConfigurationsPage_SaysWhatItIs_HowItDidInEachScenario_AndListsItsTries()
    {
        // One page a configuration, every scenario on it: the name alone, the name with a scenario beside it, and
        // name@scenario, as a file names a unit, are all that page.
        var html = await Get($"/{Exam}/configuration/rewritten");
        var page = Text(html);
        Assert.Equal(page, Text(await Get($"/{Exam}/configuration/rewritten?scenario=returns")));
        Assert.Equal(page, Text(await Get($"/{Exam}/configuration/rewritten@returns")));
        // The top says what it is: its author's sentence, who does the work, the files it lays, its labels as plain words.
        Assert.Contains("the guide rewritten: read note.txt first", page);
        Assert.Contains("Who does the work nb on", page);
        Assert.Contains("values/prompt/rewritten", page);
        Assert.Contains("Labels guide rewritten", page);
        Assert.DoesNotContain("guide=rewritten</wa-badge>", html);
        Assert.Matches(@"Tries that got it right \d+ of \d+", page);
        // A report on this one, and no comparison: the sections the canvas drew, a row a scenario, and nothing measured against another.
        foreach (var heading in new[] { "Results", "Stages", "Predictions", "Checks", "Tries" }) Assert.Contains(heading, page);
        Assert.DoesNotContain("Made of", page);
        Assert.DoesNotContain("<wa-tooltip", html);
        Assert.Contains("<div class=\"sub ra\"><span class=\"strong\">billing</span>", html);
        Assert.Contains("<div class=\"sub ra\"><span class=\"strong\">returns</span>", html);
        // A role heads its checks as one word; what it decides is the heading's title, not text on the page.
        Assert.Contains("Correctness", page);
        Assert.DoesNotContain("Correctness checks decide", page);
        Assert.DoesNotContain("<form", html);
        // Every try of it, under the scenario it ran in, each a link to the try; no other configuration's.
        Assert.Contains($"href=\"/{Exam}/try/{bank.Tries["rewritten@returns"]}\"", html);
        Assert.Contains($"href=\"/{Exam}/try/{bank.Tries["rewritten@billing"]}\"", html);
        Assert.DoesNotContain(bank.Tries["shipped@returns"], page);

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

    // project/plans/reading-tries.md, cut 6: a lost try was on no page, so nobody could be shown it.
    [Fact]
    public async Task ALostTry_IsListedOnItsOwnPage_WithWhy_AndItsStageOpens()
    {
        var exam = await Get($"/{Exam}");
        Assert.Contains($"href=\"/{Exam}/lost\">1 lost try</a>", exam);
        // Lost, so not among the practice tries, which are the ones to read as results.
        Assert.DoesNotContain(bank.Lost, await Get($"/{Exam}/practice"));
        var lost = await Get($"/{Exam}/lost");
        Assert.Contains($"href=\"/{Exam}/try/{bank.Lost}\">try {bank.Lost}</a><span class=\"small dim\">practice</span>", lost);
        Assert.Contains("billing-question: did not run: rate_limited", lost);
        Assert.Contains(">failed</wa-badge>", lost);
        Assert.DoesNotContain(bank.Practice, lost);
        // What it left is there to read.
        await Get($"/{Exam}/try/{bank.Lost}/billing-question");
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
        var html = await Get($"/{Exam}/try/{bank.Practice}");
        var stage = Text(html);
        Assert.Contains("correctness", stage);
        // It says it is practice where a reader arriving by a link sees it: a tag with what it means on hover. A counted try's does not.
        Assert.Contains(">practice</wa-badge><wa-tooltip", html);
        Assert.Contains("not counted in the exam's results", stage);
        Assert.DoesNotContain(">practice</wa-badge>", await Get($"/{Exam}/try/{bank.Tries["shipped@billing"]}"));
    }
}

/// <summary>A configuration's tries, said as a count with what the exam plans beside it, never "4 of 8" (the walk of 2026-12-17, finding 8).</summary>
public class TriesMadeTests
{
    [Fact]
    public void FewerThanPlanned_IsTheCount_ThenThePlanTipped()
    {
        var short_ = Pages.TriesMade(4, 8, t => $"<a>{t}</a>");
        Assert.StartsWith("<a>4 tries</a> · <span class=\"tip\"", short_);
        Assert.Contains(">8 planned</span>", short_);
        Assert.Contains("rests on the 4 made so far", short_);
        Assert.DoesNotContain("of 8", short_);
        Assert.Equal("1 try", Pages.TriesMade(1, 1));
        Assert.Equal("not run yet", Pages.TriesMade(0, 4));
    }
}

public class DatesTests
{
    [Fact]
    public void EveryDate_IsInOneForm_ADay_OrADayAndItsTime()
    {
        // The walk of 2026-12-17, finding 13: a Prediction's raw time, the header's and the rows' without a year.
        Assert.Equal("25 Nov 2026, 16:24 UTC", Pages.When("2026-11-25T16:24Z"));
        Assert.Equal("17 Dec 2026", Pages.Day("2026-12-17"));
        Assert.Equal("17 Dec 2026", Pages.Day("2026-12-17T22:14:03Z"));
        Assert.Equal("yesterday", Pages.When("yesterday"));
    }
}
