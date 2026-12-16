using Auspex;

namespace Auspex.Tests;

/// <summary>
/// `auspex read` (project/plans/reading-tries.md, cut 3): a stage as a page, where every cut says what it leaves out,
/// and the record whole as JSON.
/// </summary>
public class ReadingTests
{
    [Fact]
    public void AHeredoc_IsItsLineAndByteCount_AndTheCommandsAroundItStay()
    {
        var folded = Fold.Command("mkdir -p work && cd work\ncat > a.txt <<'EOF'\none\ntwo\nEOF\ncat > b.txt <<EOF\nthree\nEOF\nnpm run lint && npm run deploy");
        Assert.Equal(["mkdir -p work && cd work", "cat > a.txt <<'EOF'", "    <<heredoc EOF: 2 lines, 8 bytes>>", "cat > b.txt <<EOF", "    <<heredoc EOF: 1 line, 6 bytes>>", "npm run lint && npm run deploy"], folded.Split('\n'));
        // A heredoc never closed is counted to the end, and a long line says how much of it is left out.
        Assert.EndsWith("<<heredoc X: 2 lines, 4 bytes>>", Fold.Command("cat <<X\na\nb"));
        Assert.Equal("aaaa…[+6 characters]", Fold.Command(new string('a', 10), width: 4));
    }

    [Fact]
    public void ACutResult_SaysHowManyLinesItLeavesOut_AndAShortOneIsWhole()
    {
        var text = string.Join("\n", Enumerable.Range(1, 20).Select(i => $"line {i}"));
        var cut = Fold.HeadTail(text, 3, 2, "--step 4").Split('\n');
        Assert.Equal(["line 1", "line 2", "line 3", "…[15 lines cut: --step 4]…", "line 19", "line 20"], cut);
        Assert.Equal(text, Fold.HeadTail(text, 15, 5, "--step 4"));
        // Cutting one line saves nothing.
        Assert.Equal(text, Fold.HeadTail(text, 15, 4, "--step 4"));
        Assert.Equal("abc…[+3 characters: --step 2]", Fold.Chars("abcdef", 3, "--step 2"));
    }

    [Theory]
    [InlineData("out\n\n[stdout]\nout\n[metadata] {\"noOutputExpected\": false}", "out\n")]
    [InlineData("out\nShell cwd was reset to /app\n\n[stdout]\nout\n[stderr]\n\nShell cwd was reset to /app\n[metadata] {}", "out\nShell cwd was reset to /app\n")]
    // What is under [stdout] is not what is above it: left as it is, the metadata line aside.
    [InlineData("summary\n[stdout]\nsomething else", "summary\n[stdout]\nsomething else")]
    [InlineData("plain", "plain")]
    public void ClaudeCodesRepeatedOutput_IsSaidOnce(string result, string said) => Assert.Equal(said, Reading.SaidOnce(result));

    static TestRepo Smoke()
    {
        var repo = new TestRepo();
        repo.CopyExam("smoke");
        repo.EditJson("smoke/exam.json", e => e["tries"] = 1);
        repo.OneConfiguration();
        repo.Run("smoke");
        var exam = repo.LoadExam("smoke");
        Grade.Attempts(repo.Root, exam, Bank.Select(repo.Root, exam).Current, TextWriter.Null);
        return repo;
    }

    [Fact]
    public void AStage_ReadsAsItsStepsWhatItWroteItsChecksAndItsAnswer()
    {
        using var repo = Smoke();
        var exam = repo.LoadExam("smoke");
        var attempts = Bank.All(repo.Root, exam);
        var line = TryList.Of(repo.Root, exam).Tries.Single();

        var bash = Reading.Of(repo.Root, exam, attempts.Single(a => a.Stage == "uses-bash"));
        var call = bash.Steps.SelectMany(s => s.Calls).First();
        Assert.Equal(("bash", "shell", false), (call.Name, call.Kind, call.Error));
        Assert.NotNull(call.Result);
        Assert.Equal(bash.Steps.Last(s => s.Said.Trim().Length > 0).Id, bash.AnswerStep);

        var page = Reading.Markdown(exam, bash, line);
        Assert.StartsWith($"# smoke {line.Id}/uses-bash\n{TestRepo.A}; counted\n", page.ReplaceLineEndings("\n"));
        Assert.Contains("## Steps", page);
        Assert.Contains("    bash (shell):", page);
        Assert.Contains("    -> result:", page);
        Assert.Contains($"[{bash.AnswerStep}] agent: the answer, below", page);
        Assert.Contains($"## Answer (step {bash.AnswerStep}), whole", page);
        Assert.Contains(bash.Answer!, page);
        Assert.Contains($"`auspex read smoke {line.Id}/uses-bash --step N` prints a step whole", page);

        // One step, whole; one part, alone.
        var step = bash.Steps.First(s => s.Calls.Count > 0).Id;
        var whole = Reading.Markdown(exam, bash, line, step: step);
        Assert.StartsWith($"# smoke {line.Id}/uses-bash step {step}, whole", whole);
        Assert.DoesNotContain("## Answer", whole);
        var answer = Reading.Markdown(exam, bash, line, only: Reading.AnswerPart);
        Assert.DoesNotContain("## Steps", answer);
        Assert.Contains(bash.Answer!, answer);
        Assert.Contains("no step 99: its steps are", Assert.Throws<AuspexException>(() => Reading.Markdown(exam, bash, line, step: "99")).Message);

        // What a stage wrote is its diff's files, a small new one whole.
        var wrote = Reading.Of(repo.Root, exam, attempts.Single(a => a.Stage == "writes-a-file"));
        var file = Assert.Single(wrote.Wrote!);
        Assert.True(file.New);
        Assert.Contains($"- {file.Path} (new, +{file.Added} lines)\n      {file.Lines[0]}", Reading.Markdown(exam, wrote, line).ReplaceLineEndings("\n"));
    }

    [Fact]
    public void AStageWithNoTrajectory_SaysSo_AndTheVerbRefusesWhatItCannotName()
    {
        using var repo = Smoke();
        var exam = repo.LoadExam("smoke");
        var plain = Bank.All(repo.Root, exam).Single(a => a.Stage == "plain");
        File.Delete(Path.Combine(plain.Dir(repo.Root), Layout.TrajectoryFile));
        var reading = Reading.Of(repo.Root, exam, plain);
        Assert.StartsWith("no trajectory.json: the stage is completed", reading.NoRecord);
        Assert.Empty(reading.Steps);
        Assert.Contains("no trajectory.json", Reading.Markdown(exam, reading, null));

        Assert.Contains("has no try nope", Assert.Throws<AuspexException>(() => Verbs.Read(repo.Root, "smoke", "nope", null, null, false)).Message);
        Assert.Contains("has no stage nope: its stages are", Assert.Throws<AuspexException>(() => Verbs.Read(repo.Root, "smoke", $"{plain.Try}/nope", null, null, false)).Message);
        Assert.Contains("so say which", Assert.Throws<AuspexException>(() => Verbs.Read(repo.Root, "smoke", plain.Try, "2", null, false)).Message);
        Assert.Contains("name a try", Assert.Throws<AuspexException>(() => Verbs.Read(repo.Root, "smoke", null, null, null, false)).Message);
        Assert.Contains("--only nope: one of steps, wrote, checks, answer", Assert.Throws<AuspexException>(() => Verbs.Read(repo.Root, "smoke", null, null, "nope", false)).Message);
    }
}
