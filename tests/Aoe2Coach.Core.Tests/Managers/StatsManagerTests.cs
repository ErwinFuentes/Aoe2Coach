using Aoe2Coach.Core.Managers;
using Aoe2Coach.Core.Models;

namespace Aoe2Coach.Core.Tests.Managers;

public class StatsManagerTests
{
    [Fact]
    public async Task GetCivWinRates_orders_best_win_rate_first()
    {
        var manager = new StatsManager(new FakeStatsQueries(
            Civ("Britons", games: 20, wins: 9),    // 45%
            Civ("Franks", games: 20, wins: 13),    // 65%
            Civ("Mongols", games: 20, wins: 11))); // 55%

        var result = await manager.GetCivWinRatesAsync(new StatsFilter(), CancellationToken.None);

        Assert.Equal(["Franks", "Mongols", "Britons"], result.Select(r => r.Civilization));
    }

    [Fact]
    public async Task GetCivWinRates_puts_low_sample_civs_last_even_with_higher_win_rate()
    {
        // The bug this rule fixes: 1 game, 1 win = 100% used to top the list.
        var manager = new StatsManager(new FakeStatsQueries(
            Civ("Aztecs", games: 1, wins: 1),      // 100%, but only 1 game
            Civ("Franks", games: 40, wins: 24)));  // 60%

        var result = await manager.GetCivWinRatesAsync(new StatsFilter(), CancellationToken.None);

        Assert.Equal(["Franks", "Aztecs"], result.Select(r => r.Civilization));
        Assert.True(result[1].IsLowSample);
    }

    [Fact]
    public async Task GetCivWinRates_breaks_ties_by_number_of_games()
    {
        var manager = new StatsManager(new FakeStatsQueries(
            Civ("Huns", games: 10, wins: 5),       // 50% over 10
            Civ("Goths", games: 30, wins: 15)));   // 50% over 30

        var result = await manager.GetCivWinRatesAsync(new StatsFilter(), CancellationToken.None);

        Assert.Equal(["Goths", "Huns"], result.Select(r => r.Civilization));
    }

    [Theory]
    [InlineData(CivWinRate.MinGamesForReliableRate - 1, true)]
    [InlineData(CivWinRate.MinGamesForReliableRate, false)]
    public void IsLowSample_threshold(int games, bool expected) =>
        Assert.Equal(expected, Civ("Celts", games, wins: 0).IsLowSample);

    [Fact]
    public void WinRate_is_zero_without_games() =>
        Assert.Equal(0, Civ("Celts", games: 0, wins: 0).WinRate);

    private static CivWinRate Civ(string name, int games, int wins) =>
        new(CivilizationId: 0, name, Specialty: "Test", games, wins);
}
