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

    /// <summary>Imported replays (without participants) whose metrics are missing or older than <paramref name="version"/>.</summary>
    Task<IReadOnlyList<Replay>> GetOutdatedMetricsAsync(int version, CancellationToken cancellationToken);

    /// <summary>Number of imported replays.</summary>
    Task<int> CountImportedAsync(CancellationToken cancellationToken);

    /// <summary>Replaces the replay's metrics and sets its MetricsVersion, in one transaction.</summary>
    Task SaveMetricsAsync(int replayId, int version, IReadOnlyList<ParticipantMetrics> metrics, CancellationToken cancellationToken);

    /// <summary>The metrics of this profile id in every imported game that has them and lasted at least <paramref name="minimumGameSeconds"/>.</summary>
    Task<IReadOnlyList<ParticipantMetrics>> GetMetricsByProfileAsync(long profileId, int minimumGameSeconds, CancellationToken cancellationToken);
}
