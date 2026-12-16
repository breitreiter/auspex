using System.Text.Json.Nodes;
using Auspex;

namespace Auspex.Tests;

/// <summary>
/// A configuration built against the one it was made from (plans/whole-configurations-build-6.md): what it changed in the
/// starting workspace, what is kept of that with the exam, and the starting state a try records. Nothing here runs a model.
/// </summary>
public class BuildTests
{
    /// <summary>
    /// smoke as one stage and four configurations on a setup hook that writes prompt.txt from the declared parameters, as
    /// a product would write its prompt: tone on the first line, examples on a line well apart. shipped lays a README;
    /// rewritten and terse were made from it, and terse-two from terse. The hook also stamps a file that is never the
    /// same twice, and can be given a line of its own.
    /// </summary>
    static TestRepo Smoke(string extra = "", Action<JsonObject>? edit = null)
    {
        var repo = new TestRepo();
        repo.CopyExam("smoke");
        repo.Write("smoke/values/docs/shipped/README.md", "shipped\n");
        repo.Write("smoke/values/docs/rewritten/README.md", "rewritten\n");
        repo.Write("smoke/program.nb", "provider {{provider}}\nharness {{harness}}\nloop 2\nbudget tool_calls 3\napproval bash *\nrun {{prompt}}\n");
        WriteHook(repo, extra);
        repo.EditJson("smoke/exam.json", e =>
        {
            e["hooks"] = JsonNode.Parse("""{ "try": { "setup": "hooks/prompt.sh" } }""");
            e["tries"] = 1;
            e["params"] = JsonNode.Parse("""{ "TONE": { "default": "plain" }, "EXAMPLES": { "default": "none" } }""");
            e["stages"] = JsonNode.Parse("""[ { "id": "write", "prompt": "MOCK:tool=bash echo mine > made.txt" } ]""");
            e["configurations"] = JsonNode.Parse("""
                {
                  "shipped":   { "provider": "Mock", "model": "mock", "files": { "path": "values/docs/shipped" } },
                  "rewritten": { "from": "shipped", "files": { "path": "values/docs/rewritten" }, "note": "the README rewritten" },
                  "terse":     { "from": "shipped", "set": { "TONE": "terse" }, "note": "the prompt's tone line says terse", "why": "customers found it wordy" },
                  "terse-two": { "from": "terse", "set": { "EXAMPLES": "two" }, "note": "two examples at the end of the prompt" }
                }
                """);
            e["grading"] = JsonNode.Parse("""{ "checks": { "exit_ok": { "exit_reason": "ok" }, "wrote": { "files_touched": { "paths": ["made.txt"], "mode": "exactly" } } }, "correctness": ["exit_ok", "wrote"] }""");
            edit?.Invoke(e);
        });
        return repo;
    }

    static void WriteHook(TestRepo repo, string extra, string between = "two\\nthree\\nfour\\nfive\\nsix\\n")
    {
        repo.Write("smoke/hooks/prompt.sh", $$"""
            #!/usr/bin/env bash
            cd "$AUSPEX_WORK"
            printf 'tone: %s\n{{between}}' "$AUSPEX_PARAM_TONE" > prompt.txt
            [ "$AUSPEX_PARAM_EXAMPLES" = two ] && echo "example one; example two" >> prompt.txt
            {{extra}}
            date +%s%N > built-at.txt
            exit 0
            """.Replace("            ", ""));
        File.SetUnixFileMode(Path.Combine(repo.Root, "exams", "smoke", "hooks", "prompt.sh"), UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
    }

    static BuildResult Build(TestRepo repo, params string[] only) =>
        Auspex.Build.Run(repo.Root, repo.LoadExam("smoke"), Exam.LoadConfig(repo.Root, []), null, null, only.Length == 0 ? null : only, TextWriter.Null);

    [Fact]
    public void EachConfiguration_IsBuilt_AndItsChangeIsWhatDiffersFromTheOneItWasMadeFrom()
    {
        using var repo = Smoke();
        var result = Build(repo);
        Assert.Equal(["shipped", "rewritten", "terse", "terse-two"], result.Changes.Select(c => c.Configuration));
        Assert.Equal([null, "shipped", "shipped", "terse"], result.Changes.Select(c => c.From));

        // One made from nothing is built twice: a path the two builds disagree on is the build's own, and in nobody's change.
        var root = result.Changes[0];
        Assert.Equal(["built-at.txt"], root.Paths.Select(p => p.Path));
        Assert.Contains("not the same in the two", root.Compared);
        Assert.Contains("  not the same in two builds: built-at.txt", Auspex.Build.Describe(root, withDiff: false));
        Assert.Equal(["model mock", "provider Mock"], root.Who);

        var docs = result.Changes[1];
        Assert.Equal(("README.md", "changed"), (Assert.Single(docs.Paths).Path, docs.Paths[0].Change));
        Assert.Contains("-shipped", docs.Diff);
        Assert.Contains("+rewritten", docs.Diff);
        Assert.Empty(docs.Sets);
        Assert.Empty(docs.Who);
        Assert.StartsWith("git:", docs.Tree);

        // A parameter reaches the workspace only through the setup script, and the build shows that it did.
        var tone = result.Changes[2];
        Assert.Equal("terse", tone.Sets["TONE"]);
        Assert.Equal("prompt.txt", Assert.Single(tone.Paths).Path);
        Assert.Contains("+tone: terse", tone.Diff);
        var said = Auspex.Build.Describe(tone, withDiff: false).ToList();
        Assert.Equal("terse, made from shipped", said[0]);
        Assert.Contains("  says: the prompt's tone line says terse", said);
        Assert.Contains("  there because: customers found it wordy", said);

        // Each is held against the one it was made from, never the foot of its chain: terse-two changes the examples line and not the tone line.
        var two = result.Changes[3];
        Assert.Equal(["EXAMPLES"], two.Sets.Keys);
        Assert.Contains("+example one; example two", two.Diff);
        Assert.DoesNotContain("tone: terse", two.Diff.Split('\n').Where(l => l.StartsWith('+') || l.StartsWith('-')));

        // The scratch checkouts are gone, and each change is kept for whoever reviews it.
        Assert.False(Directory.Exists(Path.Combine(repo.Root, ".auspex", "builds", "smoke", "work")));
        Assert.True(File.Exists(Path.Combine(repo.Root, ".auspex", "builds", "smoke", "terse.json")));
    }

    [Fact]
    public void ATreeParameter_IsReadAsPartOfWhatAConfigurationChanges_ThoughItIsOutsideTheCheckout()
    {
        // readme-answers: for-scripts sets a directory the program reads; nothing of it is in the workspace.
        using var repo = new TestRepo();
        repo.CopyExam("readme-answers");
        var change = Auspex.Build.Run(repo.Root, repo.LoadExam("readme-answers"), Exam.LoadConfig(repo.Root, []), null, null, null, TextWriter.Null).Changes.Single(c => c.Configuration == "for-scripts");
        Assert.Equal("as-shipped", change.From);
        Assert.Equal(["params/README/README.md"], change.Paths.Select(p => p.Path));
        Assert.Contains("+", change.Diff);
        Assert.NotNull(change.Why);
    }

    [Fact]
    public void AConfigurationThatQuietlyDoesASecondThing_ShowsBothInItsChange_AndOneThatOnlySaysWhoDoesTheWork_ChangesNothing()
    {
        using var repo = Smoke("""[ "$AUSPEX_PARAM_TONE" = terse ] && echo fixed > note.txt""", e =>
            e["configurations"]!["other-mock"] = JsonNode.Parse("""{ "from": "shipped", "provider": "MockB", "note": "the second Mock" }"""));
        // Asked for alone, it is still built against the one it was made from, which is built for it.
        var tone = Assert.Single(Build(repo, "terse").Changes);
        Assert.Equal(["note.txt", "prompt.txt"], tone.Paths.Select(p => p.Path));

        var who = Assert.Single(Build(repo, "other-mock").Changes);
        Assert.Empty(who.Paths);
        Assert.Equal(["provider MockB"], who.Who);
        Assert.Contains("  the same starting workspace: only who does the work differs", Auspex.Build.Describe(who, withDiff: false));
    }

    [Fact]
    public void WhatBuildMeasured_IsKeptWithTheExam_AndHoldsWhileTheTwoConfigurationsAndTheBaseAreAsTheyWere()
    {
        using var repo = Smoke();
        var exam = repo.LoadExam("smoke");
        Assert.Empty(Built.Stand(exam));

        Assert.Equal(0, Verbs.Build(repo.Root, "smoke", null, null, null));
        var file = Path.Combine(repo.Root, "exams", "smoke", "built.json");
        var written = JsonNode.Parse(File.ReadAllText(file))!;
        Assert.Equal("built/1", written["schema"]!.GetValue<string>());
        Assert.Equal(["shipped", "rewritten", "terse", "terse-two"], written["built"]!.AsArray().Select(b => b!["configuration"]!.GetValue<string>()));
        var standing = Built.Stand(exam);
        Assert.Equal(4, standing.Count);
        Assert.Equal("shipped", standing["rewritten"].From);
        Assert.Equal(["README.md"], standing["rewritten"].Changed);
        Assert.Equal("changes 1 path against shipped", Built.Said(standing["rewritten"]));
        Assert.Equal("1 path not the same in two builds of it", Built.Said(standing["shipped"]));
        // Nothing records whether anyone read what a configuration changes.
        Assert.DoesNotContain("review", File.ReadAllText(file));
        // It is the exam's own file, as retired.json is: in no hash, and the report carries what it holds.
        Assert.Equal(exam.Hash, repo.LoadExam("smoke").Hash);
        Assert.Equal("changes 1 path against shipped", Built.Said(Verbs.Listed(repo.Root, exam).Configurations[1].Tries[0].Built!));

        // Built again with nothing changed, the file is left as it is: no date moves in a committed file.
        var before = File.ReadAllText(file);
        Thread.Sleep(1100);
        Assert.Equal(0, Verbs.Build(repo.Root, "smoke", null, null, null));
        Assert.Equal(before, File.ReadAllText(file));

        // A configuration that changed, and what was made from it, are no longer what was measured; the others stand.
        repo.EditJson("smoke/exam.json", e => e["configurations"]!["terse"]!["set"]!["TONE"] = "curt");
        exam = repo.LoadExam("smoke");
        Assert.Equal(["rewritten", "shipped"], Built.Stand(exam).Keys.Order());

        // A changed base asks for all of it again: the hook is part of what was measured.
        WriteHook(repo, "echo more >> prompt.txt");
        Assert.Empty(Built.Stand(repo.LoadExam("smoke")));
    }

    [Fact]
    public void ATry_StartsFromWhatSetupLeft_SoItsDiffIsTheAgentsAlone_AndARegradeRebuildsIt()
    {
        using var repo = Smoke();
        var exam = repo.LoadExam("smoke");
        var keys = Verbs.ForRun(exam, ["terse-two"]);
        Runner.Run(repo.Root, exam, Exam.LoadConfig(repo.Root, []), null, null, "test", TextWriter.Null, keys);
        var tryDir = Assert.Single(repo.TryDirs("smoke"));
        var stage = Path.Combine(tryDir, "stages", "1-write");

        // The starting state is recorded, and is the one `build` finds for the same configuration.
        var manifest = JsonNode.Parse(File.ReadAllText(Path.Combine(stage, "manifest.json")))!;
        Assert.StartsWith("git:", manifest["start_tree"]!.GetValue<string>());
        // What the hook wrote is in the try's setup patch and not in the stage's diff, so a check of what the agent touched sees only the agent.
        Assert.Contains("prompt.txt", File.ReadAllText(Path.Combine(tryDir, "setup.patch")));
        var diff = File.ReadAllText(Path.Combine(stage, "diff.patch"));
        Assert.Contains("made.txt", diff);
        Assert.DoesNotContain("prompt.txt", diff);

        var current = Bank.Select(repo.Root, exam).Current;
        Assert.All(Grade.Attempts(repo.Root, exam, current, TextWriter.Null), g => Assert.True(g.Pass));

        // With the checkout gone, the fixture, the configuration's files, the setup patch and the diff are the workspace again.
        Directory.Delete(Path.Combine(repo.Root, ".auspex", "work"), recursive: true);
        var rebuilt = Path.Combine(repo.Root, "rebuilt");
        Assert.Null(Checkout.Restore(exam.FixtureOf(exam.Stages[0])!, rebuilt, stage, exam.Configurations.Overlays(exam.Configurations.Of(keys[0])!, exam.Dir), Path.Combine(tryDir, "setup.patch")));
        Assert.StartsWith("tone: terse", File.ReadAllText(Path.Combine(rebuilt, "prompt.txt")));
        Assert.Equal("mine\n", File.ReadAllText(Path.Combine(rebuilt, "made.txt")));
    }
}
