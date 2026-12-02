using Aoe2Coach.Core.Entities;
using Aoe2Coach.Core.Models;
using Aoe2Coach.Core.Ports.Driven;

namespace Aoe2Coach.Core.Managers;

public interface IPlayerManager
{
    Task<IReadOnlyList<Player>> GetAllAsync(CancellationToken cancellationToken);

    Task<Player?> GetByIdAsync(int playerId, CancellationToken cancellationToken);

    /// <summary>Latest matches of a player, or null when the player does not exist.</summary>
    Task<IReadOnlyList<Match>?> GetMatchesAsync(int playerId, int? take, CancellationToken cancellationToken);

    /// <summary>Win rate per civ for a player, or null when the player does not exist.</summary>
    Task<IReadOnlyList<CivWinRate>?> GetCivStatsAsync(int playerId, int? mapId, CancellationToken cancellationToken);
}

public class PlayerManager(
    IPlayerStore playerStore,
    IMatchManager matchManager,
    IStatsManager statsManager) : IPlayerManager
{
    public Task<IReadOnlyList<Player>> GetAllAsync(CancellationToken cancellationToken) =>
        playerStore.GetAllAsync(cancellationToken);

    public Task<Player?> GetByIdAsync(int playerId, CancellationToken cancellationToken) =>
        playerStore.GetByIdAsync(playerId, cancellationToken);

    public async Task<IReadOnlyList<Match>?> GetMatchesAsync(int playerId, int? take, CancellationToken cancellationToken)
    {
        if (!await playerStore.ExistsAsync(playerId, cancellationToken)) return null;

        return await matchManager.GetLatestAsync(playerId, mapId: null, take, cancellationToken);
    }

    public async Task<IReadOnlyList<CivWinRate>?> GetCivStatsAsync(int playerId, int? mapId, CancellationToken cancellationToken)
    {
        if (!await playerStore.ExistsAsync(playerId, cancellationToken)) return null;

        return await statsManager.GetCivWinRatesAsync(new StatsFilter(mapId, playerId), cancellationToken);
    }
}
