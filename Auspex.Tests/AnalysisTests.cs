using System.Text.Json.Nodes;
using Auspex;

namespace Auspex.Tests;

/// <summary>
/// The Analysis (project/plans/analysis.md), on the scripted exam with known answers: the two files change nothing a try
/// meets, every address and quote is held to the exam and its bank, a stamp pins what each cited comparison read, and
/// what moved afterwards is read from the pins.
/// </summary>
public class AnalysisTests
{
    const string Id = "axes-answers";

    static readonly Lazy<TestRepo> Made = new(() =>
    {
        var repo = new TestRepo();
        repo.CopyExam(Id);
        foreach (var name in new[] { "shipped", "rewritten" })
        {
            var exam = repo.LoadExam(Id);
            Runner.Run(repo.Root, exam, Exam.LoadConfig(repo.Root, []), null, null, "test", TextWriter.Null, Verbs.ForRun(exam, [name]));
        }
        var made = repo.LoadExam(Id);
        Grade.Attempts(repo.Root, made, Bank.Select(repo.Root, made).Current, TextWriter.Null);
        return repo;
    });

    static readonly Lock Writing = new();

    /// <summary>One attempt of the bank with a step whose message can be quoted: its try, its stage, the step's id and the message.</summary>
    static (string Try, string Stage, string Step, string Message) AStep(TestRepo repo, Exam exam)
    {
        foreach (var a in Bank.Select(repo.Root, exam).Current)
        {
            var file = Path.Combine(a.Dir(repo.Root), Layout.TrajectoryFile);
            if (!File.Exists(file)) continue;
            foreach (var step in JsonNode.Parse(File.ReadAllText(file))!["steps"]!.AsArray())
                if (step!["message"] is JsonValue v && v.TryGetValue<string>(out var message) && message.Trim().Length > 12 && !message.Contains('"') && !message.Contains(']'))
                    return (a.Try, a.Stage, step["step_id"]!.ToString(), message.Trim());
        }
        throw new InvalidOperationException("no attempt of the scripted bank has a step with a message");
    }

    /// <summary>Write an Analysis, check it, and take it away again, so the tests share one bank.</summary>
    static T With<T>(string markdown, Func<TestRepo, Exam, T> read)
    {
        lock (Writing)
        {
            var repo = Made.Value;
            repo.Write($"{Id}/{Layout.AnalysisFile}", markdown);
            try { return read(repo, repo.LoadExam(Id)); }
            finally
            {
                File.Delete(Path.Combine(repo.Root, "exams", Id, Layout.AnalysisFile));
                File.Delete(Path.Combine(repo.Root, "exams", Id, Layout.AnalysisStampFile));
            }
        }
    }

    static AnalysisCheck Checked(string markdown) => With(markdown, (repo, exam) => Analysis.Check(repo.Root, exam).Check);

    [Fact]
    public void TheTwoFiles_ChangeNothingATryMeets()
    {
        var before = Made.Value.LoadExam(Id);
        With("The lead.\n", (repo, exam) =>
        {
            repo.Write($"{Id}/{Layout.AnalysisStampFile}", "{}\n");
            exam = repo.LoadExam(Id);
            Assert.Equal(before.Hash, exam.Hash);
            Assert.Equal(before.StageHashes, exam.StageHashes);
            Assert.Empty(Bank.Select(repo.Root, exam).Stale);
            foreach (var unit in exam.Assistants) Assert.Empty(Parts.Moved(before.MetOf(unit.Id!), exam.MetOf(unit.Id!)));
            return 0;
        });
    }

    [Fact]
    public void AnAnalysis_IsCheckedAgainstTheExamAndItsBank_AndCitesByTheViewersAddresses()
    {
        var (repo, exam) = (Made.Value, Made.Value.LoadExam(Id));
        var (id, stage, step, message) = AStep(repo, exam);
        var quote = message[..Math.Min(40, message.Length)];
        var check = Checked($"""
            The rewritten guide is [better on checks held](/{Id}/compare?configuration=rewritten&against=shipped).

            ## Where

            In billing [it holds more](/{Id}/compare?configuration=rewritten&scenario=billing), as [the configuration](/{Id}/configuration/rewritten?scenario=billing)
            says. One try: [this one](/{Id}/try/{id}), [its stage](/{Id}/try/{id}/{stage}), and what it said there:
            ["{quote}"](/{Id}/try/{id}/{stage}#s{step}). Elsewhere: [the docs](https://example.invalid/docs) and [a file](README.md).
            """);

        Assert.Empty(check.Problems);
        Assert.Equal("analysis-check/1", check.Schema);
        Assert.Equal(["comparison", "comparison", "configuration", "try", "attempt", "step"], check.Citations.Select(c => c.Kind));
        Assert.Equal("rewritten against shipped: better on checks held", check.Citations[0].Cites);
        Assert.StartsWith("rewritten against shipped in billing: ", check.Citations[1].Cites);
        Assert.Equal(quote, check.Citations[5].Quote);
        Assert.Equal(8, check.LeadWords);
        Assert.Null(check.Stamped);
    }

    [Fact]
    public void WhatCannotBeFound_IsAProblem_EachWithItsLineAndLink()
    {
        var (repo, exam) = (Made.Value, Made.Value.LoadExam(Id));
        var (id, stage, step, _) = AStep(repo, exam);
        var check = Checked($"""
            A lead with [no such configuration](/{Id}/compare?configuration=nobody&against=shipped).

            ## Body

            [a](/{Id}/configuration/nobody)
            [b](/{Id}/try/20200101-0000-none)
            [c](/{Id}/try/{id}/no-such-stage)
            [d](/{Id}/try/{id}/{stage}#s99999)
            ["words the agent never said"](/{Id}/try/{id}/{stage}#s{step})
            [f](/{Id}/compare?configuration=rewritten&against=shipped&as_of=2026-12-01T00:00Z)
            [g](/{Id}/compare?configuration=rewritten&scenario=nowhere)
            [h](/another-exam/try/x)
            [i](/{Id}/no-such-page)
            [j](/{Id}#prediction-nothing)
            """);

        Assert.Equal([1, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14], check.Problems.Select(p => p.Line!.Value));
        Assert.StartsWith("nobody: not a configuration", check.Problems[0].Message);
        Assert.Contains("not a try the bank", check.Problems[2].Message);
        Assert.Contains("has no such stage", check.Problems[3].Message);
        Assert.Contains("no such step", check.Problems[4].Message);
        Assert.StartsWith("the quote is not in step", check.Problems[5].Message);
        Assert.StartsWith("as_of is left off", check.Problems[6].Message);
        Assert.Contains("no such scenario", check.Problems[7].Message);
        Assert.StartsWith("an Analysis cites its own exam", check.Problems[8].Message);
        Assert.StartsWith("not an address the viewer serves", check.Problems[9].Message);
        Assert.Contains("not a prediction", check.Problems[10].Message);
        Assert.Empty(check.Citations);
    }

    [Fact]
    public void TheLead_IsRefusedOverItsBudget_AndTheWholeIsAWarning()
    {
        var long_ = string.Join(" ", Enumerable.Repeat("word", Analysis.LeadWords + 1));
        Assert.Contains("61 words", Assert.Single(Checked(long_ + "\n\n## Body\n\ntext\n").Problems).Message);
        Assert.StartsWith("there is no lead", Assert.Single(Checked("## Straight to a heading\n\ntext\n").Problems).Message);

        // A link's target and Markdown's marks are not words.
        var check = Checked($"Two [words](/{Id}/configuration/rewritten).\n\n## Body\n\n" + string.Join(" ", Enumerable.Repeat("**word**", Analysis.BodyWords)) + "\n");
        Assert.Empty(check.Problems);
        Assert.Equal((2, Analysis.BodyWords + 3), (check.LeadWords, check.Words));
        Assert.Contains("over 500", Assert.Single(check.Warnings).Message);
    }

    [Fact]
    public void AStamp_PinsWhatEachComparisonRead_AndWhatMovedIsReadFromThePins()
    {
        var markdown = $"The guide is [better on checks held](/{Id}/compare?configuration=rewritten).\n";
        With(markdown, (repo, exam) =>
        {
            var (check, stamp) = Analysis.Stamp(repo.Root, exam, "Test Harness, test-model", ["Ada"]);
            Assert.NotNull(stamp);
            Assert.Equal(("analysis/2", "Test Harness, test-model", false), (stamp.Schema, stamp.WrittenBy, check.EditedSinceStamp));
            Assert.Equal(["Ada"], stamp.With);
            Assert.Equal("Test Harness, test-model, with Ada", Analysis.Byline(stamp));
            var pin = Assert.Single(stamp.Comparisons);
            // The baseline is written into the pin's address, so the same comparison cited two ways is one pin.
            Assert.Equal(($"/{Id}/compare?configuration=rewritten&against=shipped", "better"), (pin.Address, pin.Verdict));
            // The two scenarios are read as one, so the pin holds that reading too.
            Assert.Equal(["held", "tool_calls", "tokens"], pin.Measures!.Keys);
            Assert.Equal(["billing", "returns"], pin.Cells.Select(c => c.Scenario));
            // A scenario among two only describes (rule 2), so its pin keeps the direction it went.
            Assert.Equal(Answers.Compare(repo.Root, exam, "rewritten", null, null, null).Cells.Select(c => c.Held!.Direction), pin.Cells.Select(c => c.Measures["held"]));
            Assert.All(pin.Cells, c => Assert.Equal(["held", "tool_calls", "tokens"], c.Measures.Keys));
            Assert.Equal(["rewritten", "shipped"], stamp.Configurations);

            // Read back as written, and nothing has moved.
            var read = Analysis.ReadStamp(exam.Dir)!;
            Assert.Equal(stamp.Markdown, read.Markdown);
            Assert.Empty(Analysis.Moved(repo.Root, exam, read, markdown).Lines);

            // A name carries over when none is given, and an empty one takes it off.
            Assert.Equal(["Ada"], Analysis.Stamp(repo.Root, exam, "Test Harness, test-model", null).Stamp!.With);
            Assert.Null(Analysis.Stamp(repo.Root, exam, "Test Harness, test-model", [""]).Stamp!.With);

            // The text is no longer the one checked.
            Assert.Equal(["Edited since it was checked: what it cites has not been held to the exam since."], Analysis.Moved(repo.Root, exam, read, markdown + "\nMore.\n").Lines);

            // Unclear and too few both say there is no evidence either way: a pin of one read as the other has not moved.
            static string Other(string a) => a switch { "unclear" => "too_few", "too_few" => "unclear", _ => a };
            // Read as one, since a scenario among two has a direction and no assessment.
            var swapped = pin.Measures!.ToDictionary(m => m.Key, m => Other(m.Value));
            Assert.NotEqual(pin.Measures!.Values, swapped.Values);
            Assert.Empty(Analysis.Moved(repo.Root, exam, read with { Comparisons = [pin with { Measures = swapped }] }, markdown).Lines);

            // A comparison that read otherwise when written: both words, by the citation's address and as a line.
            Assert.NotEqual("worse", pin.Cells[0].Measures["held"]);
            var then = read with { Comparisons = [pin with { Verdict = "worse", Cells = [pin.Cells[0] with { Measures = new() { ["held"] = "worse" } }, pin.Cells[1]] }] };
            var moved = Analysis.Moved(repo.Root, exam, then, markdown);
            Assert.StartsWith("worse on checks held when written, better on checks held now; checks held in billing: confirmed worse when written, ", moved.ByAddress[pin.Address]);
            Assert.EndsWith(" now", moved.ByAddress[pin.Address]);
            Assert.Equal($"rewritten against shipped: {moved.ByAddress[pin.Address]}.", Assert.Single(moved.Lines));
            return 0;
        });
    }

    [Fact]
    public void AStamp_PinsHowACitedPredictionCameOut_AndSaysWhenItReadsOtherwise()
    {
        var markdown = $"The guide was [predicted](/{Id}#prediction-calls) to take more calls.\n";
        With(markdown, (repo, _) =>
        {
            var file = Path.Combine(repo.Root, "exams", Id, "predictions", "calls.json");
            Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            File.WriteAllText(file, """{"configuration": "rewritten", "scenario": "billing", "changes": [{"metric": "tool_calls", "direction": "more"}], "written": "2026-12-01"}""");
            try
            {
                var exam = repo.LoadExam(Id);
                var (check, written) = Analysis.Stamp(repo.Root, exam, "Test Harness, test-model", null);
                Assert.Empty(check.Problems.Select(p => p.Message));
                var stamp = written!;
                var pin = Assert.Single(stamp.Predictions!);
                Assert.Equal(("calls", "tool_calls more"), (pin.Name, Assert.Single(pin.Changes).Key));
                Assert.Empty(Analysis.Moved(repo.Root, exam, Analysis.ReadStamp(exam.Dir)!, markdown).Lines);

                var other = pin.Changes["tool_calls more"] == "supported" ? "contradicted" : "supported";
                var moved = Analysis.Moved(repo.Root, exam, stamp with { Predictions = [pin with { Changes = new() { ["tool_calls more"] = other } }] }, markdown);
                var said = $"tool_calls more: {other} when written, {pin.Changes["tool_calls more"].Replace('_', ' ')} now";
                Assert.Equal(said, moved.ByAddress[$"/{Id}#prediction-calls"]);
                Assert.Equal($"The prediction calls: {said}.", Assert.Single(moved.Lines));

                // A stamp from before predictions were pinned is still read, and says nothing of them.
                File.WriteAllText(Analysis.StampFileOf(exam), File.ReadAllText(Analysis.StampFileOf(exam)).Replace("analysis/2", "analysis/1"));
                Assert.Equal("analysis/1", Analysis.ReadStamp(exam.Dir)!.Schema);
            }
            finally { Directory.Delete(Path.GetDirectoryName(file)!, true); }
            return 0;
        });
    }

    [Fact]
    public void AStamp_IsNotWrittenWhileSomethingIsAProblem()
    {
        With($"[nobody](/{Id}/configuration/nobody)\n", (repo, exam) =>
        {
            var (check, stamp) = Analysis.Stamp(repo.Root, exam, "Test Harness, test-model", null);
            Assert.Null(stamp);
            Assert.Single(check.Problems);
            Assert.False(File.Exists(Analysis.StampFileOf(exam)));
            return 0;
        });
    }

    [Fact]
    public void AChecksWhy_IsTheSameMarkdown_AndALinkThatLeadsNowhereIsSaid()
    {
        var (repo, exam) = (Made.Value, Made.Value.LoadExam(Id));
        var (id, stage, step, message) = AStep(repo, exam);
        var quote = message[..Math.Min(40, message.Length)];
        var name = exam.CheckNames[0];

        var html = Analysis.Inline(Id, $"Added after [\"{quote}\"](/{Id}/try/{id}/{stage}#s{step}), see <b>the</b> [docs](https://example.invalid/).");
        Assert.Contains($"<a href=\"/{Id}/try/{id}/{stage}#s{step}\" class=\"cite\">", html);
        Assert.Contains("<a href=\"https://example.invalid/\">docs</a>", html);
        Assert.DoesNotContain("<p>", html);
        Assert.DoesNotContain("<b>", html);

        List<string> Said(string why)
        {
            lock (Writing)
            {
                var file = Path.Combine(repo.Root, "exams", Id, "exam.json");
                var before = File.ReadAllText(file);
                var json = JsonNode.Parse(before)!;
                json["grading"]!["checks"]![name]!["why"] = why;
                File.WriteAllText(file, json.ToJsonString());
                try { return Analysis.WhyLinks(repo.Root, repo.LoadExam(Id)); }
                finally { File.WriteAllText(file, before); }
            }
        }

        Assert.Empty(Said($"Seen [\"{quote}\"](/{Id}/try/{id}/{stage}#s{step}) and [elsewhere](https://example.invalid/)."));
        Assert.Equal($"check '{name}': its why links to /{Id}/try/nobody/{stage}#s1, and the bank here holds no try nobody", Assert.Single(Said($"Seen [here](/{Id}/try/nobody/{stage}#s1).")));
        Assert.EndsWith("and the stage's transcript has no step 99999", Assert.Single(Said($"Seen [here](/{Id}/try/{id}/{stage}#s99999).")));
        Assert.EndsWith($"and the quote is not in step {step}", Assert.Single(Said($"Seen [\"words it never said\"](/{Id}/try/{id}/{stage}#s{step}).")));
        Assert.Contains("not an address the viewer serves", Assert.Single(Said($"Seen [here](/{Id}/nowhere/at/all).")));
    }

    [Theory]
    [InlineData("the cheapest price", true)]
    [InlineData("thecheapest   price", true)]                       // whitespace aside, as a judge's quote is held
    [InlineData("I followed ... the cheapest price", true)]         // parts, in order
    [InlineData("the cheapest price ... I followed", false)]
    [InlineData("I followed … quote_at_checkout returns", true)]    // the step's backticks, which the page does not show
    [InlineData("`quote_at_checkout` returns", true)]
    [InlineData("the dearest price", false)]
    [InlineData("...", false)]
    public void AQuote_IsTheStepsOwnWords(string quote, bool found) =>
        Assert.Equal(found, Analysis.Quoted(["an unrelated result", "I followed the reference. `quote_at_checkout` returns\nthe cheapest price."], quote));

    [Fact]
    public void AStepsWords_AreTheSame_WhicheverVersionOfAtifTheFileIsIn()
    {
        using var repo = new TestRepo();
        var v1 = Path.Combine(repo.Root, "v1.json");
        File.WriteAllText(v1, """
            {"schema_version":"ATIF-v1.7","session_id":"s","agent":{"name":"nb","version":"1"},"steps":[
              {"step_id":1,"source":"user","message":"fix it"},
              {"step_id":2,"source":"agent","message":"Looking at the tests.","reasoning_content":"The price is rounded twice.",
               "tool_calls":[{"tool_call_id":"c1","function_name":"bash","arguments":{"command":"dotnet test"},"extra":{"approved":"deny","approval_reason":"default-deny (no rule)"}}],
               "observation":{"results":[{"source_call_id":"c1","content":"6 of 6 passed"}]}}]}
            """);
        var v2 = Path.Combine(repo.Root, "v2.json");
        Atif.Net.AtifTrajectoriesDocument.Load(v1).Save(v2);
        Assert.StartsWith("{\"type\":\"meta\"", File.ReadAllText(v2));

        foreach (var file in new[] { v1, v2 })
        {
            var texts = Analysis.StepTexts(Analysis.StepOf(file, "2")!);
            foreach (var said in new[] { "Looking at the tests.", "The price is rounded twice.", "bash", "dotnet test", "6 of 6 passed", "default-deny (no rule)" })
                Assert.Contains(said, texts);
            Assert.DoesNotContain("c1", texts);
            Assert.Null(Analysis.StepOf(file, "9"));
        }
        Assert.Null(Analysis.StepOf(Path.Combine(repo.Root, "none.json"), "2"));
        File.WriteAllText(v1, "{\"steps\":[{\"step_id\":2}]}");
        Assert.Null(Analysis.StepOf(v1, "2"));
    }

    [Fact]
    public void ALinkToSomewhereElse_IsNoAddress_AndOneOfTheExamIsReadByItsParts()
    {
        Assert.Null(Analysis.AddressOf(Id, "https://example.invalid/x"));
        Assert.Null(Analysis.AddressOf(Id, "README.md"));
        Assert.Null(Analysis.AddressOf(Id, "#what-is-open"));
        Assert.Equal(("step", "t1", "a stage", "6"), Analysis.AddressOf(Id, $"/{Id}/try/t1/a%20stage#s6") is { } s ? (s.Kind, s.Try, s.Stage, s.Step) : default);
        Assert.Equal(("comparison", "a b", "c", "billing"), Analysis.AddressOf(Id, $"/{Id}/compare?configuration=a%20b&against=c&scenario=billing") is { } c ? (c.Kind, c.Configuration, c.Against, c.Scenario) : default);
        Assert.Equal("prediction", Analysis.AddressOf(Id, $"/{Id}#prediction-faster")!.Kind);
        Assert.Null(Analysis.AddressOf(Id, "/elsewhere/try/t1")!.Kind);
    }
}
