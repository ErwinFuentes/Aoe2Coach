using Aoe2Coach.Core.Managers;
using Aoe2Coach.Core.Models;

namespace Aoe2Coach.Core.Tests.Managers;

public class ReplayManagerTests
{
    [Fact]
    public void Check_accepts_a_1v1_against_the_ai_and_flags_it()
    {
        var check = ReplayManager.Check(Parsed(Human(1), Ai(2)));

        Assert.True(check.Accepted);
        Assert.Empty(check.Problems);
        Assert.True(check.VsAi);
    }

    [Fact]
    public void Check_accepts_a_1v1_between_humans()
    {
        var check = ReplayManager.Check(Parsed(Human(1), Human(2)));

        Assert.True(check.Accepted);
        Assert.False(check.VsAi);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(4)]
    [InlineData(8)]
    public void Check_rejects_games_that_are_not_1v1(int playerCount)
    {
        var players = Enumerable.Range(1, playerCount).Select(Human).ToArray();

        var check = ReplayManager.Check(Parsed(players));

        Assert.False(check.Accepted);
        Assert.Contains($"{playerCount} players", Assert.Single(check.Problems));
    }

    [Fact]
    public void Check_rejects_a_game_without_a_human()
    {
        var check = ReplayManager.Check(Parsed(Ai(1), Ai(2)));

        Assert.False(check.Accepted);
        Assert.Contains("no human player", Assert.Single(check.Problems));
        Assert.False(check.VsAi); // only meaningful for accepted replays
    }

    [Fact]
    public void Check_explains_an_unsupported_game_version()
    {
        var check = ReplayManager.Check(ReplayParseResult.Failed("could not parse", gameBuild: 188329, saveVersion: 68.9));

        Assert.False(check.Accepted);
        var problem = Assert.Single(check.Problems);
        Assert.Contains("build 188329, save 68.9", problem); // invariant culture: never "68,9"
        Assert.Contains("can't be read yet", problem);
    }

    [Fact]
    public void Check_says_a_campaign_mission_is_not_coached_instead_of_blaming_the_version()
    {
        var check = ReplayManager.Check(ReplayParseResult.Failed("could not parse", 188329, 68.9, isCampaign: true));

        var problem = Assert.Single(check.Problems);
        Assert.Contains("campaign mission", problem);
        Assert.DoesNotContain("version", problem);
    }

    [Fact]
    public void Check_explains_a_file_that_is_not_a_replay()
    {
        var check = ReplayManager.Check(ReplayParseResult.Failed("Not a readable replay file"));

        Assert.Contains("couldn't be read as an Age of Empires II DE replay", Assert.Single(check.Problems));
    }

    [Fact]
    public async Task CheckAsync_checks_what_the_parser_returns()
    {
        var manager = new ReplayManager(new FakeReplayParser(Parsed(Human(1))));

        var check = await manager.CheckAsync(Stream.Null, CancellationToken.None);

        Assert.False(check.Accepted);
    }

    private static ReplayParseResult Parsed(params ReplayPlayer[] players) =>
        new(Parsed: true, Error: null, GameBuild: 162286, SaveVersion: 66.6, Map: "Arabia", DurationSeconds: 1500, players);

    private static ReplayPlayer Human(int number) =>
        new(number, $"Player {number}", "Franks", IsAi: false, ProfileId: 1000 + number, Won: null);

    private static ReplayPlayer Ai(int number) =>
        new(number, "AI", "Mongols", IsAi: true, ProfileId: null, Won: null);
}
