using Aoe2Coach.Api.DataAccess;
using Aoe2Coach.Core.Entities;
using Aoe2Coach.Core.Models;
using Aoe2Coach.Core.Ports.Driven;
using Microsoft.EntityFrameworkCore;

namespace Aoe2Coach.Api.Adapters.Driven;

public class MatchStore(AppDbContext db) : IMatchStore
{
    public async Task<IReadOnlyList<Match>> GetLatestAsync(MatchFilter filter, CancellationToken cancellationToken)
    {
        var query = WithDetails();

        if (filter.PlayerId is not null) query = query.Where(m => m.Players.Any(p => p.PlayerId == filter.PlayerId));
        if (filter.MapId is not null) query = query.Where(m => m.MapId == filter.MapId);

        return await query
            .OrderByDescending(m => m.PlayedAtUtc)
            .Take(filter.Take)
            .ToListAsync(cancellationToken);
    }

    public Task<Match?> GetByIdAsync(int matchId, CancellationToken cancellationToken) =>
        WithDetails().FirstOrDefaultAsync(m => m.Id == matchId, cancellationToken);

    /// <summary>Read-only query with map, players and civs loaded.</summary>
    private IQueryable<Match> WithDetails() =>
        db.Matches
            .AsNoTracking()
            .AsSplitQuery() // one query per collection, avoids a big cartesian JOIN
            .Include(m => m.Map)
            .Include(m => m.Players).ThenInclude(mp => mp.Player)
            .Include(m => m.Players).ThenInclude(mp => mp.Civilization);
}
