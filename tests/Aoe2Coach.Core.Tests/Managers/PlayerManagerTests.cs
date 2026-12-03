using Aoe2Coach.Core.Managers;

namespace Aoe2Coach.Core.Tests.Managers;

public class PlayerManagerTests
{
    [Fact]
    public async Task GetMatches_returns_null_for_unknown_player()
    {
        var manager = CreateManager(existingPlayerIds: [1]);

        var result = await manager.GetMatchesAsync(playerId: 99, take: null, CancellationToken.None);

        Assert.Null(result);
    }

    [Fact]
    public async Task GetCivStats_filters_by_player_and_map()
    {
        var statsQueries = new FakeStatsQueries();
        var manager = CreateManager(existingPlayerIds: [3], statsQueries);

        var result = await manager.GetCivStatsAsync(playerId: 3, mapId: 7, CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal(3, statsQueries.LastFilter!.PlayerId);
        Assert.Equal(7, statsQueries.LastFilter.MapId);
    }

    private static PlayerManager CreateManager(int[] existingPlayerIds, FakeStatsQueries? statsQueries = null) =>
        new(new FakePlayerStore(existingPlayerIds),
            new MatchManager(new FakeMatchStore()),
            new StatsManager(statsQueries ?? new FakeStatsQueries()));
}
