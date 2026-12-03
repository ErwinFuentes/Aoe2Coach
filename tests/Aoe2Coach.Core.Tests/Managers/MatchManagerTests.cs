using Aoe2Coach.Core.Managers;

namespace Aoe2Coach.Core.Tests.Managers;

public class MatchManagerTests
{
    [Theory]
    [InlineData(null, MatchManager.DefaultTake)] // not given -> default
    [InlineData(0, 1)]                           // too small -> clamped up
    [InlineData(5, 5)]
    [InlineData(500, MatchManager.MaxTake)]      // too big -> clamped down
    public async Task GetLatest_never_asks_the_store_for_an_unbounded_list(int? take, int expected)
    {
        var store = new FakeMatchStore();
        var manager = new MatchManager(store);

        await manager.GetLatestAsync(playerId: null, mapId: null, take, CancellationToken.None);

        Assert.Equal(expected, store.LastFilter!.Take);
    }
}
