using Aoe2Coach.Core.Models;
using Aoe2Coach.Core.Ports.Driven;

namespace Aoe2Coach.Core.Managers;

public interface IStatsManager
{
    Task<Overview> GetOverviewAsync(CancellationToken cancellationToken);

    /// <summary>Win rate per civilization, best first.</summary>
    Task<IReadOnlyList<CivWinRate>> GetCivWinRatesAsync(StatsFilter filter, CancellationToken cancellationToken);
}

public class StatsManager(IStatsQueries statsQueries) : IStatsManager
{
    public Task<Overview> GetOverviewAsync(CancellationToken cancellationToken) =>
        statsQueries.GetOverviewAsync(cancellationToken);

    public async Task<IReadOnlyList<CivWinRate>> GetCivWinRatesAsync(StatsFilter filter, CancellationToken cancellationToken)
    {
        var winRates = await statsQueries.GetCivWinRatesAsync(filter, cancellationToken);

        // Business rule: best civ first; ties broken by sample size (more games = more reliable).
        return winRates
            .OrderByDescending(w => w.WinRate)
            .ThenByDescending(w => w.Games)
            .ToList();
    }
}
