using Aoe2Coach.Core.Entities;

namespace Aoe2Coach.Core.Ports.Driven;

/// <summary>Stored replays: imported games and rejected uploads.</summary>
public interface IReplayStore
{
    /// <summary>With its participants loaded.</summary>
    Task<Replay?> GetByHashAsync(string fileHash, CancellationToken cancellationToken);

    /// <summary>With its participants loaded.</summary>
    Task<Replay?> GetByIdAsync(int replayId, CancellationToken cancellationToken);

    /// <summary>Newest game first (upload time for replays that have no game time), with participants.</summary>
    Task<IReadOnlyList<Replay>> GetLatestAsync(int take, CancellationToken cancellationToken);

    /// <summary>
    /// Saves the replay and sets its Id. Returns false, and saves nothing, when a replay with the same
    /// file hash was stored in the meantime (two uploads of one file at the same moment).
    /// </summary>
    Task<bool> AddAsync(Replay replay, CancellationToken cancellationToken);

    Task RemoveAsync(int replayId, CancellationToken cancellationToken);
}
