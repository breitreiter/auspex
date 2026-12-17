using System.Text.Json.Nodes;
using Auspex;

namespace Auspex.Tests;

/// <summary>`auspex check`: one check, as the exam on disk has it, asked of tries already made, with nothing graded; and a script that says it reads the record.</summary>
public class CheckTrialTests
{
    static (TestRepo Repo, string Try) Graded()
    {
        var repo = new TestRepo();
        repo.CopyExam("smoke");
        repo.OneConfiguration();
        repo.EditJson("smoke/exam.json", e => e["tries"] = 1);
        repo.Run("smoke");
        var exam = repo.LoadExam("smoke");
        Grade.Attempts(repo.Root, exam, Bank.Select(repo.Root, exam).Current, TextWriter.Null);
        return (repo, Path.GetFileName(repo.TryDir("smoke", TestRepo.A, 1)));
    }

    static CheckTrialAnswer Tried(TestRepo repo, string check, List<string>? tries = null, bool linked = false)
    {
        var exam = repo.LoadExam("smoke");
        return CheckTrial.Try(repo.Root, exam, check, CheckTrial.Asked(repo.Root, exam, check, Bank.Select(repo.Root, exam).Read, tries, linked), null, TextWriter.Null);
    }

    static string[] Files(string dir) => Directory.GetFiles(dir, "*", SearchOption.AllDirectories).Order().Select(f => $"{f} {File.GetLastWriteTimeUtc(f).Ticks} {new FileInfo(f).Length}").ToArray();

    [Fact]
    public void ANewCheck_IsAskedOfTheTriesMade_WhereItsWhyPointsFirst_AndNothingIsWritten()
    {
        var (repo, id) = Graded();
        using var _ = repo;
        var before = Files(repo.TryDir("smoke", TestRepo.A, 1));
        repo.EditJson("smoke/exam.json", e => e["grading"]!["checks"]!["ran-bash"] = new JsonObject
        {
            ["tools_used"] = new JsonArray("bash"),
            ["why"] = $"The agent [ran a command where none was asked](/smoke/try/{id}/loops) in one try.",
        });

        var answer = Tried(repo, "ran-bash");

        Assert.Equal(("check/1", "observation", "built_in"), (answer.Schema, answer.Role, answer.Kind));
        Assert.Equal(["loops", "plain", "uses-bash", "writes-a-file"], answer.Attempts.Select(r => r.Stage).Order());
        // The address is the step the check found, where the transcript names its steps.
        Assert.Equal(("loops", true, Verdict.Pass, $"/smoke/try/{id}/loops#s2"), (answer.Attempts[0].Stage, answer.Attempts[0].Linked, answer.Attempts[0].Verdict, answer.Attempts[0].Address));
        Assert.Equal(new() { [Verdict.Pass] = 2, [Verdict.Fail] = 2 }, answer.Verdicts);
        Assert.All(answer.Attempts, r => Assert.Null(r.OnFile));
        Assert.Equal((0, 0, 0), (answer.Differ, answer.NotRun, answer.Regrade));
        // No checks.json, no grade and so no standard: the try is as it was.
        Assert.Equal(before, Files(repo.TryDir("smoke", TestRepo.A, 1)));

        Assert.Equal(["loops"], Tried(repo, "ran-bash", linked: true).Attempts.Select(r => r.Stage));
        Assert.Equal(4, Tried(repo, "ran-bash", tries: [id]).Attempts.Count);
        var said = CheckTrial.Said(answer);
        Assert.Equal("check 'ran-bash' (observation; built in) asked of 4 stages in 1 try; nothing is graded and no standard is made", said[0]);
        Assert.Equal("  where its why points:", said[1]);
        Assert.Contains("  2 fail, 2 pass", said);
    }

    [Fact]
    public void AnEditedCheck_IsHeldAgainstTheLastGrade()
    {
        var (repo, _) = Graded();
        using var _r = repo;
        repo.EditStage("smoke", "plain", s => s["expect"]!["answer_contains"] = "goodbye");

        var answer = Tried(repo, "says-expected");

        var plain = answer.Attempts.Single(r => r.Stage == "plain");
        Assert.Equal((Verdict.Fail, Verdict.Pass), (plain.Verdict, plain.OnFile));
        Assert.Equal(1, answer.Differ);
        Assert.Contains(CheckTrial.Said(answer), l => l.Contains("a/1/plain  fail (was pass)"));
    }

    [Fact]
    public void AScriptThatReadsTheRecord_HasTheTrajectoryAndTheDiff_AndNoWorkspace()
    {
        var (repo, _) = Graded();
        using var _r = repo;
        repo.WriteScript("smoke/record/wrote.sh", """
            #!/bin/bash
            [ -z "$AUSPEX_WORK" ] || { echo "was told a workspace: $AUSPEX_WORK"; exit 3; }
            [ -s "$AUSPEX_TRAJECTORY" ] || { echo "no trajectory"; exit 3; }
            grep -q '"schema": *"steps/1"' "$AUSPEX_STEPS" && grep -q '"calls"' "$AUSPEX_STEPS" || { echo "no steps handed over: $AUSPEX_STEPS"; exit 3; }
            grep -q made.txt "$AUSPEX_DIFF" && { echo "made.txt is in the diff"; exit 0; }
            echo "made.txt is not in the diff"; exit 1
            """);
        repo.EditJson("smoke/exam.json", e => e["grading"]!["checks"]!["wrote"] = new JsonObject { ["script"] = "record/wrote.sh", ["reads"] = "record", ["description"] = "the diff holds made.txt" });

        var answer = Tried(repo, "wrote");

        Assert.Equal("script_record", answer.Kind);
        Assert.Equal((Verdict.Pass, "made.txt is in the diff"), (answer.Attempts.Single(r => r.Stage == "writes-a-file").Verdict, answer.Attempts.Single(r => r.Stage == "writes-a-file").Reason));
        Assert.Equal(new() { [Verdict.Pass] = 1, [Verdict.Fail] = 3 }, answer.Verdicts);
    }

    [Fact]
    public void ReadsIsAScriptChecks_AndTheRecordIsAllItNames()
    {
        var (repo, _) = Graded();
        using var _r = repo;
        repo.EditJson("smoke/exam.json", e => e["grading"]!["checks"]!["ran-bash"] = new JsonObject { ["tools_used"] = new JsonArray("bash"), ["reads"] = "record" });
        Assert.Contains(repo.Problems("smoke"), p => p.Message.Contains("only a script check says what it reads"));
        repo.EditJson("smoke/exam.json", e => e["grading"]!["checks"]!["ran-bash"]!["reads"] = "workspace");
        Assert.Contains(repo.Problems("smoke"), p => p.Message.Contains("\"record\" is the one thing a check can say it reads"));
        // And it is kept under record/, which no verifier is compiled with.
        repo.WriteScript("smoke/checks/elsewhere.sh", "#!/bin/bash\nexit 0\n");
        repo.EditJson("smoke/exam.json", e => e["grading"]!["checks"]!["ran-bash"] = new JsonObject { ["script"] = "checks/elsewhere.sh", ["reads"] = "record", ["description"] = "d" });
        Assert.Contains(repo.Problems("smoke"), p => p.Message.Contains("a script that reads the record is kept under record/ (\"record/elsewhere.sh\")"));
    }

    [Fact]
    public void ACheckTheExamDoesNotHave_OrATryTheBankDoesNot_IsRefused()
    {
        var (repo, _) = Graded();
        using var _r = repo;
        var exam = repo.LoadExam("smoke");
        var read = Bank.Select(repo.Root, exam).Read;
        Assert.StartsWith("exam 'smoke' has no check 'nope' (", Assert.Throws<AuspexException>(() => CheckTrial.Asked(repo.Root, exam, "nope", read, null, false)).Message);
        Assert.StartsWith("--try 20260101-0000-none: not a current or practice try of exam 'smoke' among those asked for", Assert.Throws<AuspexException>(() => CheckTrial.Asked(repo.Root, exam, "exit_ok", read, ["20260101-0000-none"], false)).Message);
        Assert.StartsWith("--linked: the why of check 'exit_ok' links to no try", Assert.Throws<AuspexException>(() => CheckTrial.Asked(repo.Root, exam, "exit_ok", read, null, true)).Message);
    }
}
