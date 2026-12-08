using Aoe2Coach.Core.Metrics;
using Aoe2Coach.Core.Models;

namespace Aoe2Coach.Core.Tests.Metrics;

public class ReplayMetricsCalculatorTests
{
    private static readonly ReplayPlayer Me = new(1, "Niwer", "Magyars", IsAi: false, ProfileId: 2306987, Won: false, Eapm: 68);
    private static readonly ReplayPlayer Opponent = new(2, "AI", "Goths", IsAi: true, ProfileId: null, Won: true, Eapm: 640);

    [Fact]
    public void Age_up_has_the_click_and_the_moment_it_was_reached()
    {
        // Numbers from a real game: Feudal clicked at 6:36, reached 130 s later.
        var metrics = Calculate(
            ageUps: [new AgeUp(1, "Feudal", 526.9)],
            research: [new ResearchClick(1, "Feudal Age", 396.0)]);

        Assert.Equal(396, metrics.FeudalClickSeconds);
        Assert.Equal(527, metrics.FeudalSeconds);
    }

    [Fact]
    public void A_double_click_counts_once()
    {
        var metrics = Calculate(
            ageUps: [new AgeUp(1, "Castle", 1365.2)],
            research: [new ResearchClick(1, "Castle Age", 1205.2), new ResearchClick(1, "Castle Age", 1205.4)]);

        Assert.Equal(1205, metrics.CastleClickSeconds);
    }

    [Fact]
    public void After_a_cancel_the_click_that_went_through_counts()
    {
        // Clicked at 6:00, cancelled, clicked again at 7:00; reached at 9:10 (7:00 + 130 s).
        var metrics = Calculate(
            ageUps: [new AgeUp(1, "Feudal", 550)],
            research: [new ResearchClick(1, "Feudal Age", 360), new ResearchClick(1, "Feudal Age", 420)]);

        Assert.Equal(420, metrics.FeudalClickSeconds);
    }

    [Fact]
    public void An_age_clicked_but_not_reached_has_a_click_and_no_time()
    {
        // The game ended while Castle Age was being researched.
        var metrics = Calculate(
            ageUps: [new AgeUp(1, "Feudal", 534)],
            research: [new ResearchClick(1, "Castle Age", 1100)]);

        Assert.Equal(1100, metrics.CastleClickSeconds);
        Assert.Null(metrics.CastleSeconds);
        Assert.Null(metrics.ImperialClickSeconds);
        Assert.Null(metrics.ImperialSeconds);
    }

    [Fact]
    public void Loom_is_the_first_Loom_click()
    {
        var metrics = Calculate(research: [new ResearchClick(1, "Loom", 296.9), new ResearchClick(1, "Loom", 297.1)]);

        Assert.Equal(297, metrics.LoomSeconds);
    }

    [Fact]
    public void Another_players_age_ups_and_clicks_are_not_mine()
    {
        var all = ReplayMetricsCalculator.Calculate(Parsed(
            ageUps: [new AgeUp(2, "Feudal", 600)],
            research: [new ResearchClick(2, "Loom", 100)]));

        var mine = all.Single(m => m.Number == 1);
        Assert.Null(mine.FeudalSeconds);
        Assert.Null(mine.LoomSeconds);
        Assert.Equal(600, all.Single(m => m.Number == 2).FeudalSeconds);
    }

    [Fact]
    public void The_AI_has_age_ups_but_no_eapm()
    {
        var all = ReplayMetricsCalculator.Calculate(Parsed(ageUps: [new AgeUp(2, "Feudal", 706)]));

        var ai = all.Single(m => m.Number == 2);
        Assert.Equal(706, ai.FeudalSeconds);
        Assert.Null(ai.FeudalClickSeconds); // the AI's clicks are not in the file
        Assert.Null(ai.Eapm);
        Assert.Equal(68, all.Single(m => m.Number == 1).Eapm);
    }

    [Fact]
    public void A_parser_that_reports_no_events_gives_empty_metrics_not_an_error()
    {
        var metrics = Calculate(ageUps: null, research: null);

        Assert.Null(metrics.FeudalSeconds);
        Assert.Null(metrics.LoomSeconds);
    }

    private static Entities.ParticipantMetrics Calculate(
        IReadOnlyList<AgeUp>? ageUps = null, IReadOnlyList<ResearchClick>? research = null) =>
        ReplayMetricsCalculator.Calculate(Parsed(ageUps, research)).Single(m => m.Number == 1);

    private static ReplayParseResult Parsed(IReadOnlyList<AgeUp>? ageUps = null, IReadOnlyList<ResearchClick>? research = null) =>
        new(Parsed: true, Error: null, GameBuild: 188329, SaveVersion: 68.9, Map: "Arabia", DurationSeconds: 1800,
            [Me, Opponent], AgeUps: ageUps, Research: research);
}
