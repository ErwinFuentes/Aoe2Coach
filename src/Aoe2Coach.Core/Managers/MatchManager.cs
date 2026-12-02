using Aoe2Coach.Core.Entities;
using Aoe2Coach.Core.Models;
using Aoe2Coach.Core.Ports.Driven;

namespace Aoe2Coach.Core.Managers;

public interface IMatchManager
{
    Task<IReadOnlyList<Match>> GetLatestAsync(int? playerId, int? mapId, int? take, CancellationToken cancellationToken);

    Task<Match?> GetByIdAsync(int matchId, CancellationToken cancellationToken);
}

public class MatchManager(IMatchStore matchStore) : IMatchManager
{
    public const int DefaultTake = 20;
    public const int MaxTake = 100;

    public Task<IReadOnlyList<Match>> GetLatestAsync(int? playerId, int? mapId, int? take, CancellationToken cancellationToken)
    {
        // Business rule: never return an unbounded list.
        var filter = new MatchFilter(playerId, mapId, Math.Clamp(take ?? DefaultTake, 1, MaxTake));

        return matchStore.GetLatestAsync(filter, cancellationToken);
    }

    public Task<Match?> GetByIdAsync(int matchId, CancellationToken cancellationToken) =>
        matchStore.GetByIdAsync(matchId, cancellationToken);
}
