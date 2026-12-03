using Aoe2Coach.Core.Models;
using Aoe2Coach.Core.Ports.Driven;

namespace Aoe2Coach.Core.Managers;

public interface IStatsManager
{
    Task<Overview> GetOverviewAsync(CancellationToken cancellationToken);

    /// <summary>Win rate per civilization, best first; civs with too few games go last.</summary>
    Task<IReadOnlyList<CivWinRate>> GetCivWinRatesAsync(StatsFilter filter, CancellationToken cancellationToken);
}

public class StatsManager(IStatsQueries statsQueries) : IStatsManager
{
    public Task<Overview> GetOverviewAsync(CancellationToken cancellationToken) =>
        statsQueries.GetOverviewAsync(cancellationToken);

    public async Task<IReadOnlyList<CivWinRate>> GetCivWinRatesAsync(StatsFilter filter, CancellationToken cancellationToken)
    {
        var winRates = await statsQueries.GetCivWinRatesAsync(filter, cancellationToken);

        // Business rules:
        // 1. Civs with too few games go last, otherwise "1 game, 1 win = 100%" tops the list.
        // 2. Within each group, best win rate first.
        // 3. Ties broken by sample size (more games = more reliable).
        return winRates
            .OrderBy(w => w.IsLowSample)
            .ThenByDescending(w => w.WinRate)
            .ThenByDescending(w => w.Games)
            .ToList();
    }
}
