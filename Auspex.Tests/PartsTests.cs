using System.Text.Json.Nodes;
using Auspex;

namespace Auspex.Tests;

/// <summary>
/// A try's record of parts (slice 0 of project/plans/whole-configurations-build.md): each part of what it met, compared
/// part by part with today's, so what moved is said by name and only the tries it touched go stale. The table of edits is
/// checked on the record itself, with nothing run; then a few on tries actually made, and the tries made before parts
/// were recorded.
/// </summary>
public class PartsTests
{
    const string A = TestRepo.A, B = TestRepo.B;

    static TestRepo Smoke()
    {
        var repo = new TestRepo();
        repo.CopyExam("smoke");
        return repo;
    }

    /// <summary>The parts that moved in each configuration across an edit, by key; none moved is an empty list.</summary>
    static Dictionary<string, List<string>> Across(TestRepo repo, string examId, Action edit)
    {
        var before = repo.LoadExam(examId);
        var records = before.Assistants.ToDictionary(a => a.Id!, a => before.MetOf(a.Id!));
        edit();
        var after = repo.LoadExam(examId);
        return records.ToDictionary(r => r.Key, r => Parts.Moved(r.Value, after.MetOf(r.Key)).Select(m => m.Part).ToList());
    }

    [Fact]
    public void TheSourceOfAFixtureAScenarioNames_StalesTheTriesMadeThere_AndNoOthers()
    {
        // Issue 22: a fixture named by an axis value, as a scenario's was then, was in no hash.
        using var repo = new TestRepo();
        repo.CopyExam("code-change");
        var exam = repo.LoadExam("code-change");
        var moved = Across(repo, "code-change", () => File.AppendAllText(Path.Combine(repo.Root, "fixtures", "ledger", "repo", "README.md"), "\none more line\n"));
        foreach (var a in exam.Assistants)
            Assert.Equal(Scenarios.Split(a.Id!).Scenario == "ledger" ? [Parts.FixtureSource] : [], moved[a.Id!]);
    }

    [Fact]
    public void AStageTakenOut_StalesNoConfiguration_UnlessTheExamIsChained()
    {
        // A try that has a stage no longer asked keeps counting: the stage's attempts are orphaned (slice 3).
        using var repo = Smoke();
        var moved = Across(repo, "smoke", () => TakeOut(repo, "loops"));
        Assert.Empty(moved[A]);
        Assert.Empty(moved[B]);

        using var chained = Smoke();
        chained.EditJson("smoke/exam.json", e => e["chained"] = true);
        moved = Across(chained, "smoke", () => TakeOut(chained, "loops"));
        Assert.Equal([Parts.Stages], moved[A]);
        Assert.Equal([Parts.Stages], moved[B]);
    }

    static void TakeOut(TestRepo repo, string stage) => repo.EditJson("smoke/exam.json", e =>
    {
        var stages = e["stages"]!.AsArray();
        stages.Remove(stages.Single(s => s!["id"]!.GetValue<string>() == stage));
    });

    [Fact]
    public void AStageAddedToAnotherScenario_LeavesThisOnesTriesCurrent()
    {
        // Before parts were recorded, every try of the exam went stale here.
        using var repo = Smoke();
        repo.EditJson("smoke/exam.json", e =>
        {
            var stages = e["stages"]!.AsArray().Select(s => s!.DeepClone()).ToList();
            e.Remove("stages");
            e.Remove("fixture");
            e["scenarios"] = new JsonObject
            {
                ["here"] = new JsonObject { ["fixture"] = "note", ["stages"] = new JsonArray([.. stages.Skip(1)]) },
                ["there"] = new JsonObject { ["fixture"] = "note", ["stages"] = new JsonArray(stages[0]) },
            };
        });
        var moved = Across(repo, "smoke", () => repo.EditJson("smoke/exam.json", e => e["scenarios"]!["there"]!["stages"]!.AsArray().Add(JsonNode.Parse("""{"id": "only-there", "prompt": "MOCK:response=b"}"""))));
        Assert.Equal(4, moved.Count);
        Assert.All(moved, m => Assert.Equal(Scenarios.Split(m.Key).Scenario == "there" ? [Parts.Stages] : [], m.Value));
    }

    [Theory]
    [InlineData("chained")]
    [InlineData("nb.mounts")]
    [InlineData("hook.try.setup")]
    [InlineData("hook.configuration.setup")]
    [InlineData("program")]
    [InlineData("fixture.built")]
    [InlineData("fixture.source")]
    public void AnEditToWhatEveryTryMeets_StalesEveryTry_ByThatPartsName(string part)
    {
        using var repo = Smoke();
        Action edit = part switch
        {
            "chained" => () => repo.EditJson("smoke/exam.json", e => e["chained"] = true),
            "nb.mounts" => () => repo.EditJson("smoke/exam.json", e => e["nb"] = JsonNode.Parse("""{"mounts": {"work": "/work"}}""")),
            "hook.try.setup" => () => File.AppendAllText(Path.Combine(repo.Root, "exams", "smoke", "hooks", "try-setup.sh"), "\n# one more line\n"),
            "hook.configuration.setup" => () => File.AppendAllText(Path.Combine(repo.Root, "exams", "smoke", "hooks", "configuration-setup.sh"), "\n# one more line\n"),
            "program" => () => File.AppendAllText(Path.Combine(repo.Root, "exams", "smoke", "program.nb"), "\n# one more line\n"),
            "fixture.built" => () => repo.EditJson("../fixtures/note/fixture.json", f => f["image"]!["from"] = "mcr.microsoft.com/dotnet/sdk:9.0"),
            _ => () => File.WriteAllText(Path.Combine(repo.Root, "fixtures", "note", "repo", "another.txt"), "another file\n"),
        };
        var moved = Across(repo, "smoke", edit);
        Assert.Equal([part], moved[A]);
        Assert.Equal([part], moved[B]);
    }

    [Fact]
    public void AParametersDefault_IsWhatATryIsSet_SoItStalesBySets()
    {
        using var repo = Smoke();
        repo.EditJson("smoke/exam.json", e => e["params"] = JsonNode.Parse("""{"GREETING": {"default": "hello"}}"""));
        var moved = Across(repo, "smoke", () => repo.EditJson("smoke/exam.json", e => e["params"]!["GREETING"]!["default"] = "goodbye"));
        Assert.Equal([Parts.Sets], moved[A]);
        var exam = repo.LoadExam("smoke");
        Assert.Equal("""{"GREETING":"goodbye"}""", exam.MetOf(A).Parts[Parts.Sets]);
    }

    [Fact]
    public void AValuesFile_StalesTheConfigurationThatLaysIt_ByLays()
    {
        using var repo = Smoke();
        var moved = Across(repo, "smoke", () => File.AppendAllText(Path.Combine(repo.Root, "exams", "smoke", "values", "extra", "smoke", "README.md"), "\none more line\n"));
        Assert.Empty(moved[A]);
        Assert.Equal([Parts.Lays], moved[B]);
    }

    [Fact]
    public void AFileUnderAFixturesServices_StalesItsTries_ByFixtureServices()
    {
        // Compiled into the image, never in a hash until now.
        using var repo = new TestRepo();
        repo.CopyExam("evidence-harbor");
        var services = repo.LoadExam("evidence-harbor").Fixtures["tally"].Def.Image!.Services!;
        var moved = Across(repo, "evidence-harbor", () => File.AppendAllText(Path.Combine(repo.Root, "fixtures", "tally", services, "one-more.txt"), "x\n"));
        Assert.All(moved.Values, m => Assert.Equal([Parts.FixtureServices], m));
    }

    [Fact]
    public void TheStandardAndAReadersWords_AreNoPart()
    {
        using var repo = Smoke();
        var moved = Across(repo, "smoke", () =>
        {
            repo.EditStage("smoke", "plain", s => s["about"] = "Another sentence");
            repo.EditStage("smoke", "plain", s => s["expect"] = JsonNode.Parse("""{"answer_contains": "world"}"""));
            File.AppendAllText(Path.Combine(repo.Root, "exams", "smoke", "checks", "answer-nonempty.sh"), "\n# one more line\n");
            repo.EditJson("smoke/exam.json", e => { e["description"] = "Another"; e["tries"] = 5; e["labels"] = JsonNode.Parse("""{"kind": "x"}"""); });
            repo.EditJson("smoke/exam.json", e => e["axes"]!["assistant"]!["values"]!["mock"]!["note"] = "another note");
        });
        Assert.All(moved.Values, Assert.Empty);
    }

    [Fact]
    public void AnEditUndone_IsCurrentAgain_AndTwoAtOnceAreBothNamed()
    {
        using var repo = Smoke();
        var exam = repo.LoadExam("smoke");
        var met = exam.MetOf(A);
        repo.EditJson("smoke/exam.json", e => { e["chained"] = true; e["nb"] = JsonNode.Parse("""{"mounts": {"work": "/work"}}"""); });
        Assert.Equal([Parts.Chained, Parts.NbMounts], Parts.Moved(met, repo.LoadExam("smoke").MetOf(A)).Select(m => m.Part));
        repo.EditJson("smoke/exam.json", e => { e.Remove("chained"); e.Remove("nb"); });
        Assert.Empty(Parts.Moved(met, repo.LoadExam("smoke").MetOf(A)));
    }

    [Fact]
    public void AMovedPart_IsSaidByName_AJsonPartByTheFieldsThatDiffer()
    {
        using var repo = Smoke();
        var then = repo.LoadExam("smoke").MetOf(A);
        repo.EditJson("smoke/exam.json", e => e["axes"]!["assistant"]!["values"]!["mock"]!["model"] = "mock-2");
        repo.EditJson("smoke/exam.json", e => e["chained"] = true);
        File.WriteAllText(Path.Combine(repo.Root, "fixtures", "note", "repo", "another.txt"), "another file\n");
        var now = repo.LoadExam("smoke").MetOf(A);
        var said = Parts.Moved(then, now).ToDictionary(m => m.Part, m => Parts.Describe(m, "note"));
        Assert.Equal("who changed (model: mock then, mock-2 now)", said[Parts.Who]);
        Assert.Equal("chained changed (false then, true now)", said[Parts.Chained]);
        Assert.Equal($"fixture.source of note changed ({then.Parts[Parts.FixtureSource][7..15]} then, {now.Parts[Parts.FixtureSource][7..15]} now)", said[Parts.FixtureSource]);
    }

    [Fact]
    public void TheStagesPart_IsSaidByTheStages()
    {
        void Edit(TestRepo repo)
        {
            TakeOut(repo, "loops");
            repo.EditStage("smoke", "plain", s => s["prompt"] = "MOCK:response=hello again");
            repo.EditJson("smoke/exam.json", e => e["stages"]!.AsArray().Add(JsonNode.Parse("""{"id": "another", "prompt": "MOCK:response=x"}""")));
        }
        // Not chained, a try is short of stages and that is all that is said: one taken out moves nothing.
        using var repo = Smoke();
        var then = repo.LoadExam("smoke").MetOf(A);
        Edit(repo);
        Assert.Equal("lacks stage plain as it is now; lacks stage another", Parts.DescribeStages(then, repo.LoadExam("smoke").MetOf(A)));

        using var chained = Smoke();
        chained.EditJson("smoke/exam.json", e => e["chained"] = true);
        then = chained.LoadExam("smoke").MetOf(A);
        Edit(chained);
        Assert.Equal("stages changed (loops no longer asked; another asked now; plain changed)", Parts.DescribeStages(then, chained.LoadExam("smoke").MetOf(A)));

        using var reordered = Smoke();
        reordered.EditJson("smoke/exam.json", e => e["chained"] = true);
        var before = reordered.LoadExam("smoke").MetOf(A);
        reordered.EditJson("smoke/exam.json", e => { var stages = e["stages"]!.AsArray(); var last = stages[3]!; stages.RemoveAt(3); stages.Insert(0, last); });
        Assert.Equal("stages changed (their order changed)", Parts.DescribeStages(before, reordered.LoadExam("smoke").MetOf(A)));
    }

    [Fact]
    public void TheRecord_IsTheSameFromTwoRootsAtDifferentPaths()
    {
        // Or a published root, read on another machine, would find every try stale.
        using var one = Smoke();
        using var two = Smoke();
        var (a, b) = (one.LoadExam("smoke"), two.LoadExam("smoke"));
        Assert.NotEqual(one.Root, two.Root);
        foreach (var key in new[] { A, B })
        {
            Assert.Equal(a.MetOf(key).Parts, b.MetOf(key).Parts);
            Assert.Equal(a.MetOf(key).Stages, b.MetOf(key).Stages);
        }
    }

    // On tries actually made.

    static TestRepo Made()
    {
        var repo = Smoke();
        repo.OneConfiguration();
        repo.Run("smoke");
        return repo;
    }

    [Fact]
    public void ATryRecordsWhatItMet_AndIsStaleByWhatMoved_AndCurrentWhenItIsUndone()
    {
        using var repo = Made();
        var met = Runner.ReadJson<Met>(Path.Combine(repo.TryDir("smoke", A, 1), Layout.MetFile))!;
        Assert.Equal(Met.SchemaName, met.Schema);
        Assert.Equal(repo.LoadExam("smoke").MetOf(A).Parts, met.Parts);
        Assert.Equal(["plain", "uses-bash", "loops", "writes-a-file"], met.Stages.Select(s => s.Id));

        var added = Path.Combine(repo.Root, "fixtures", "note", "repo", "another.txt");
        File.WriteAllText(added, "another file\n");
        var exam = repo.LoadExam("smoke");
        var selection = Bank.Select(repo.Root, exam);
        Assert.Empty(selection.Current);
        Assert.All(selection.Stale, s => Assert.StartsWith("fixture.source of note changed (", s.Why));
        Assert.Equal("  1 try no longer matches, left out: " + selection.Stale[0].Why, Bank.Describe(selection.Stale, "left out").First());

        File.Delete(added);
        Assert.Equal(4, Bank.Select(repo.Root, repo.LoadExam("smoke")).Current.Count);
    }

    [Fact]
    public void ATryNeverBegun_IsMatchedByItsLogEntrysRecord()
    {
        using var repo = Made();
        var exam = repo.LoadExam("smoke");
        var entry = Bank.Entries(repo.Root, "smoke").Single();
        Assert.Equal(exam.MetOf(A).Parts, entry.Configurations.Single().Met!.Parts);
        File.Delete(Path.Combine(repo.TryDir("smoke", A, 1), Layout.MetFile));
        var a = Bank.Of(repo.Root, exam).First();
        Assert.Null(a.Met!.Adopted);
        Assert.Null(Bank.Stale(exam, a));
    }

    [Fact]
    public void APublishedRoot_CarriesEachTrysRecord_AndReadsBackCurrent()
    {
        using var repo = Made();
        var exam = repo.LoadExam("smoke");
        Grade.Attempts(repo.Root, exam, Bank.Select(repo.Root, exam).Current, TextWriter.Null);
        var dest = Path.Combine(repo.Root, "published");
        var (answer, _) = Auspex.Publish.Make(repo.Root, exam, dest, null, PublishMachine.This(repo.Root));
        Assert.Equal("published", answer.Did);
        var tryId = Path.GetFileName(repo.TryDir("smoke", A, 1));
        Assert.True(File.Exists(Path.Combine(dest, "bank", "smoke", "tries", tryId, Layout.MetFile)));
        Assert.Equal(4, Bank.Select(dest, Exam.Load(dest, "smoke", [])!).Current.Count);
    }

    // Tries made before parts were recorded.

    /// <summary>Make the bank look as a run before slice 0 left it: no met.json, no record in the entry, and every stage under the one job hash.</summary>
    static void AsMadeBefore(TestRepo repo)
    {
        var exam = repo.LoadExam("smoke");
        foreach (var entry in Bank.Entries(repo.Root, "smoke"))
        {
            var file = Layout.LogEntryFileIn(repo.Root, entry.Id);
            var node = JsonNode.Parse(File.ReadAllText(file))!.AsObject();
            foreach (var c in node["configurations"]!.AsArray()) c!.AsObject().Remove("met");
            foreach (var s in node["stage_hashes"]!.AsArray()) s!["hash"] = exam.EarlierJobHash;
            File.WriteAllText(file, node.ToJsonString());
            foreach (var tryId in entry.Attempts.Select(a => a.Id!).Distinct())
            {
                File.Delete(Path.Combine(Layout.Try(repo.Root, "smoke", tryId), Layout.MetFile));
                foreach (var manifest in Directory.GetFiles(Layout.Try(repo.Root, "smoke", tryId), Layout.ManifestFile, SearchOption.AllDirectories))
                {
                    var m = JsonNode.Parse(File.ReadAllText(manifest))!.AsObject();
                    m["stage"]!["hash"] = exam.EarlierJobHash;
                    File.WriteAllText(manifest, m.ToJsonString());
                }
            }
        }
    }

    static string MetFile(TestRepo repo) => Path.Combine(repo.TryDir("smoke", A, 1), Layout.MetFile);

    [Fact]
    public void ATryMadeBefore_IsGivenARecord_NamingWhatCouldNotBeChecked_AndListWritesNothing()
    {
        using var repo = Smoke();
        repo.OneConfiguration();
        repo.EditJson("smoke/exam.json", e => e["params"] = JsonNode.Parse("""{"GREETING": {"default": "hello"}}"""));
        repo.Run("smoke");
        AsMadeBefore(repo);

        var exam = repo.LoadExam("smoke");
        var selection = Bank.Select(repo.Root, exam);
        Assert.Equal(4, selection.Current.Count);
        Assert.Equal([Parts.Sets], selection.Current[0].Met!.Adopted!.Taken);
        Verbs.List(repo.Root, "smoke");
        Assert.False(File.Exists(MetFile(repo)));

        var log = new StringWriter();
        Runner.Run(repo.Root, exam, Exam.LoadConfig(repo.Root, []), null, null, "test", log);
        Assert.StartsWith("1 try from before parts were recorded was given a record; 1 part of it could not be checked and was taken as it is today: sets\n", log.ToString());
        Assert.Equal([Parts.Sets], Runner.ReadJson<Met>(MetFile(repo))!.Adopted!.Taken);

        // From then on it is matched like any other: a later edit to a part that was taken is caught.
        repo.EditJson("smoke/exam.json", e => e["params"]!["GREETING"]!["default"] = "goodbye");
        Assert.All(Bank.Select(repo.Root, repo.LoadExam("smoke")).Stale, s => Assert.StartsWith("sets changed (GREETING: hello then, goodbye now)", s.Why));
    }

    [Fact]
    public void ATryMadeBefore_WithoutTheExamAsItStood_TakesHowItsStagesRan_AndStillReadsItsStagesOffItsRun()
    {
        using var repo = Made();
        AsMadeBefore(repo);
        Directory.Delete(Path.Combine(repo.Root, "exams-seen"), recursive: true);
        var a = Bank.Of(repo.Root, repo.LoadExam("smoke")).First();
        Assert.Equal([Parts.Chained], a.Met!.Adopted!.Taken);
        Assert.Equal(["plain", "uses-bash", "loops", "writes-a-file"], a.Met.Stages.Select(s => s.Id));
    }

    [Fact]
    public void ATryMadeBefore_WhoseFixtureMovedUnderIt_IsStaleByFixtureSource_AtOnce()
    {
        // The audit issue 22 asks for: the fixture's source is read off the try's own manifests.
        using var repo = Made();
        AsMadeBefore(repo);
        foreach (var manifest in Directory.GetFiles(repo.TryDir("smoke", A, 1), Layout.ManifestFile, SearchOption.AllDirectories))
        {
            var m = JsonNode.Parse(File.ReadAllText(manifest))!.AsObject();
            m["fixture"]!["hash"] = "sha256:00000000aaaaaaaa";
            File.WriteAllText(manifest, m.ToJsonString());
        }
        var stale = Bank.Select(repo.Root, repo.LoadExam("smoke")).Stale;
        Assert.Equal(4, stale.Count);
        Assert.All(stale, s => Assert.StartsWith("fixture.source of note changed (00000000 then, ", s.Why));
    }

    [Fact]
    public void ATryMadeBefore_WhoseEarlierHashesMoved_StaysStale_AndSaysSo()
    {
        using var repo = Made();
        AsMadeBefore(repo);
        repo.EditStage("smoke", "plain", s => s["prompt"] = "MOCK:response=hello again");
        var exam = repo.LoadExam("smoke");
        Assert.Null(Bank.Of(repo.Root, exam).First().Met);
        Assert.All(Bank.Select(repo.Root, exam).Stale, s => Assert.StartsWith("made before parts were recorded, and the stages changed (", s.Why));
        Assert.Null(Parts.Adopt(repo.Root, exam));
        Assert.False(File.Exists(MetFile(repo)));
    }
}
