namespace Auspex.Tests;

// `auspex <verb> --help` printed the whole usage; a verb's own help is cut from it, so the two never disagree.
public class HelpTests
{
    [Fact]
    public void AVerbsHelp_IsItsEntry_AndTheFlagsThatNameIt()
    {
        var setup = Program.HelpFor("setup")!;
        Assert.StartsWith("usage: auspex setup", setup);
        Assert.Contains("ask for each variable", setup);
        Assert.Contains("--check", setup);
        Assert.Contains("--probe", setup);
        // Neither another verb's flag nor a general one whose words never name setup.
        Assert.DoesNotContain("--practice", setup);
        Assert.DoesNotContain("--configuration", setup);

        var run = Program.HelpFor("run")!;
        // Named in a list of verbs (`list, run, grade:`), and a general flag whose own words name run.
        Assert.Contains("--config <file>", run);
        Assert.Contains("--configuration <name>", run);
        Assert.Contains("--practice", run);
        Assert.DoesNotContain("--probe", run);

        // "to be read:" inside run's description of --practice is not read's.
        Assert.DoesNotContain("--practice", Program.HelpFor("read")!);
        Assert.Null(Program.HelpFor("nope"));
    }
}
