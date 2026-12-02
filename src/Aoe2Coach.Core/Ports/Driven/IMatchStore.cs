using Aoe2Coach.Core.Entities;
using Aoe2Coach.Core.Models;

namespace Aoe2Coach.Core.Ports.Driven;

public interface IMatchStore
{
    /// <summary>Latest matches (newest first), with map, players and civs loaded.</summary>
    Task<IReadOnlyList<Match>> GetLatestAsync(MatchFilter filter, CancellationToken cancellationToken);

    Task<Match?> GetByIdAsync(int matchId, CancellationToken cancellationToken);
}
