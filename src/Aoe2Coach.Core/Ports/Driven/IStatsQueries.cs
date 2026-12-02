using Aoe2Coach.Core.Models;

namespace Aoe2Coach.Core.Ports.Driven;

/// <summary>Read-only analytics queries (aggregations over matches).</summary>
public interface IStatsQueries
{
    Task<Overview> GetOverviewAsync(CancellationToken cancellationToken);

    Task<IReadOnlyList<CivWinRate>> GetCivWinRatesAsync(StatsFilter filter, CancellationToken cancellationToken);
}
