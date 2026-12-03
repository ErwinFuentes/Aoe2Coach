using Aoe2Coach.Api.DataAccess;
using Aoe2Coach.Core.Models;
using Aoe2Coach.Core.Ports.Driven;
using Microsoft.EntityFrameworkCore;

namespace Aoe2Coach.Api.Adapters.Driven;

/// <summary>EF Core implementation of the analytics port.</summary>
public class StatsQueries(AppDbContext db) : IStatsQueries
{
    public async Task<Overview> GetOverviewAsync(CancellationToken cancellationToken)
    {
        // Five small queries, one after another (a DbContext can't run two at once).
        // Fine for a dashboard; could become a single SELECT with subqueries if it ever matters.
        var matches = await db.Matches.CountAsync(cancellationToken);
        var players = await db.Players.CountAsync(cancellationToken);
        var civilizations = await db.Civilizations.CountAsync(cancellationToken);
        var maps = await db.Maps.CountAsync(cancellationToken);
        var avgDuration = await db.Matches.AverageAsync(m => (double?)m.DurationSeconds, cancellationToken) ?? 0;

        return new Overview(matches, players, civilizations, maps, avgDuration);
    }

    public async Task<IReadOnlyList<CivWinRate>> GetCivWinRatesAsync(StatsFilter filter, CancellationToken cancellationToken)
    {
        var query = db.MatchPlayers.AsNoTracking();

        if (filter.MapId is not null) query = query.Where(mp => mp.Match.MapId == filter.MapId);
        if (filter.PlayerId is not null) query = query.Where(mp => mp.PlayerId == filter.PlayerId);

        // One query: translated into a single GROUP BY in SQL Server (see the logged SQL in the console).
        return await query
            .GroupBy(mp => new { mp.CivilizationId, mp.Civilization.Name, mp.Civilization.Specialty })
            .Select(g => new CivWinRate(
                g.Key.CivilizationId,
                g.Key.Name,
                g.Key.Specialty,
                g.Count(),
                g.Count(mp => mp.Won)))
            .ToListAsync(cancellationToken);
    }
}
