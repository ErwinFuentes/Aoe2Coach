using Aoe2Coach.Core.Entities;

namespace Aoe2Coach.Core.Ports.Driven;

public interface IPlayerStore
{
    /// <summary>All players, highest Elo first.</summary>
    Task<IReadOnlyList<Player>> GetAllAsync(CancellationToken cancellationToken);

    Task<Player?> GetByIdAsync(int playerId, CancellationToken cancellationToken);

    Task<bool> ExistsAsync(int playerId, CancellationToken cancellationToken);
}
