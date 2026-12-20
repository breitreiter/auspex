using Auspex;

namespace Auspex.Tests;

/// <summary>The report of an exam with axes (plans/axes-build.md, slice 3): the stratified comparison, checked against numbers worked by hand.</summary>
public class ConfigurationsTests
{
    [Fact]
    public void OneStratum_IsMannWhitney()
    {
        var one = Configurations.Stratified([([4, 5, 6], [1, 2, 3])], higherIsBetter: true);
        Assert.Equal(Tries.MannWhitneyP([4, 5, 6], [1, 2, 3]), one.P, 9);
        Assert.Equal("better", one.Direction);
        Assert.False(one.Confirmed);   // 3 against 3 cannot be confirmed alone: p = 2/20
    }

    [Fact]
    public void TwoStrataTheSameWay_ConfirmWhatNeitherCouldAlone()
    {
        // Each stratum is at its extreme: 1 deal in 20. Both at once, either way round: 2 * (1/20)^2.
        var both = Configurations.Stratified([([4, 5, 6], [1, 2, 3]), ([14, 15, 16], [11, 12, 13])], higherIsBetter: true);
        Assert.Equal(0.005, both.P, 9);
        Assert.True(both.Confirmed);
        Assert.Equal((18, 0, 0), (both.Higher, both.Lower, both.Tied));
        Assert.Equal(0.005, Configurations.MinP([(3, 3), (3, 3)]), 9);
        // A try is ranked only inside its own stratum: the second stratum's values all being higher than the first's changes nothing.
        Assert.Equal(both.P, Configurations.Stratified([([4, 5, 6], [1, 2, 3]), ([4, 5, 6], [1, 2, 3])], higherIsBetter: true).P, 9);
    }

    [Fact]
    public void StrataThatDisagree_CancelOut_AndFewerIsBetterTurnsTheWordRound()
    {
        var opposed = Configurations.Stratified([([4, 5, 6], [1, 2, 3]), ([1, 2, 3], [4, 5, 6])], higherIsBetter: true);
        Assert.Equal("no_difference", opposed.Direction);
        Assert.Equal(1, opposed.P, 9);

        var fewer = Configurations.Stratified([([1, 2, 3], [4, 5, 6]), ([1, 2, 3], [4, 5, 6])], higherIsBetter: false);
        Assert.Equal("better", fewer.Direction);
        Assert.True(fewer.Confirmed);
    }

    [Fact]
    public void OneTryASide_InThreeStrata_CannotConfirm_AndSaysSo()
    {
        // code-change's shape: one try of each assistant in each of three repositories.
        var thin = Configurations.Stratified([([1], [0]), ([1], [0]), ([1], [0])], higherIsBetter: true);
        Assert.Equal(0.25, thin.P, 9);
        Assert.Equal(0.25, Configurations.MinP([(1, 1), (1, 1), (1, 1)]), 9);
        Assert.False(thin.Confirmed);
    }

    [Fact]
    public void Ties_AreHalfAWinEach_AndAllTiedIsTheSame()
    {
        var tied = Configurations.Stratified([([2, 2], [2, 2]), ([3, 3], [3, 3])], higherIsBetter: true);
        Assert.Equal("no_difference", tied.Direction);
        Assert.Equal(8, tied.Tied);
        Assert.Equal(1, tied.P, 9);
    }

    // Rule 1 of plans/reading-across-scenarios.md: the scenarios are read as one whichever way each points, and a comparison reverses only where both ways are confirmed.
    // axes-answers has two scenarios, billing and returns; these tries are made up, each giving the correctness checks it held of 4.
    static Comparison CompareMade(double[] billing, double[] billingAgainst, double[] returns, double[] returnsAgainst)
    {
        using var repo = new TestRepo();
        repo.CopyExam("axes-answers");
        var exam = repo.LoadExam("axes-answers");
        ConfigurationTries Made(string name, string scenario, double[] held)
        {
            var rows = held.Select((h, i) => new TryRow(i + 1, null, (int)h, 4, h == 4, null, null, 0, [], 1, 100, 1000)).ToList();
            return new ConfigurationTries(exam.Configurations.Of(Scenarios.Unit(name, scenario))!.Key, rows.Count, 0, 0, rows.Count(r => r.Passed), null, [], rows);
        }
        var byKey = new[] { Made("rewritten", "billing", billing), Made("shipped", "billing", billingAgainst), Made("rewritten", "returns", returns), Made("shipped", "returns", returnsAgainst) }.ToDictionary(t => t.Id);
        return Configurations.Compare(exam, byKey, "rewritten", "shipped");
    }

    [Fact]
    public void ScenariosConfirmedBothWays_Reverse_AndAreStillReadAsOne()
    {
        var c = CompareMade([4, 4, 4, 4], [0, 0, 0, 0], [0, 0, 0, 0], [4, 4, 4, 4]);
        Assert.Equal(Configurations.Reverses, c.Verdict);
        Assert.Equal((true, true), (c.Cells[0].Held!.Confirmed, c.Cells[1].Held!.Confirmed));
        // Read as one all the same: the opposite differences cancel, and the tally and the scenarios each way say so.
        Assert.NotNull(c.Pooled);
        Assert.Equal((Measure.NoDifference, 16, 16, 0), (c.Pooled.Held.Direction, c.Pooled.Held.Higher, c.Pooled.Held.Lower, c.Pooled.Held.Tied));
        Assert.Equal(new Pointing(1, 1, 0), c.Pooled.Held.Pointing);
        Assert.Matches(@"^rewritten against shipped, over 2 of 2 scenarios: \d+ of \d+ tries passed, against \d+ of \d+; ", c.Sentence);
        Assert.Contains("reverses on correctness checks held, confirmed better in billing (p = 0.029) and confirmed worse in returns (p = 0.029). Opposite differences cancel when read as one, no difference seen on correctness checks held.", c.Sentence);
    }

    [Fact]
    public void ScenariosPointingBothWays_Unconfirmed_AreReadAsOne_NotAVerdict()
    {
        // billing leans better, returns a little worse: no scenario is confirmed, so the split is in the tally and the verdict is the one reading.
        var c = CompareMade([4, 4, 3, 3], [3, 3, 2, 2], [2, 2, 3, 3], [3, 3, 3, 3]);
        Assert.Equal((false, false), (c.Cells[0].Held!.Confirmed, c.Cells[1].Held!.Confirmed));
        Assert.Equal(("better", "worse"), (c.Cells[0].Held!.Direction, c.Cells[1].Held!.Direction));
        Assert.NotNull(c.Pooled);
        Assert.Equal(c.Pooled.Held.Direction, c.Verdict);
        Assert.Equal(new Pointing(1, 1, 0), c.Pooled.Held.Pointing);
        Assert.Equal(c.Cells.Sum(k => k.Held!.Higher), c.Pooled.Held.Higher);
        Assert.Matches(@"over 2 of 2 scenarios: \d+ of \d+ tries passed, against \d+ of \d+; read as one, .*; by scenario, better in 1, worse in 1\.", c.Sentence);
        // Every measure of the whole try is read as one, and points.
        Assert.Equal(new Pointing(0, 0, 2), c.Pooled.ToolCalls!.Pointing);
        Assert.Null(c.Cells[0].Held!.Pointing);
    }

    [Fact]
    public void ReadAsOne_SaysWhyNothingCouldBeConfirmed()
    {
        // Four against four in each of two scenarios could confirm, so where nothing can it is because the tries came out alike.
        var alike = CompareMade([4, 4, 4, 4], [4, 4, 4, 4], [3, 3, 3, 3], [3, 3, 3, 3]);
        Assert.Contains("no difference seen on correctness checks held, which tries this much alike could not have shown to differ", alike.Sentence);
        // One against one in each could confirm nothing however it fell: this many tries (it said so wrongly until 2026-12-13, given 0 and 0 for the counts).
        var few = CompareMade([4], [3], [3], [2]);
        Assert.Contains("better on correctness checks held, which this many tries cannot confirm", few.Sentence);
    }
}
