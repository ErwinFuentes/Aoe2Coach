using Aoe2Coach.Core.Entities;
using Aoe2Coach.Core.Models;
using Aoe2Coach.Core.Ports.Driven;

namespace Aoe2Coach.Core.Tests;

// Hand-written fakes for the ports. No mocking library: each fake is a few lines,
// returns canned data and records what the manager asked for.

internal sealed class FakeStatsQueries(params CivWinRate[] winRates) : IStatsQueries
{
    public StatsFilter? LastFilter { get; private set; }

    public Task<Overview> GetOverviewAsync(CancellationToken cancellationToken) =>
        Task.FromResult(new Overview(0, 0, 0, 0, 0));

    public Task<IReadOnlyList<CivWinRate>> GetCivWinRatesAsync(StatsFilter filter, CancellationToken cancellationToken)
    {
        LastFilter = filter;
        return Task.FromResult<IReadOnlyList<CivWinRate>>(winRates);
    }
}

internal sealed class FakeMatchStore : IMatchStore
{
    public MatchFilter? LastFilter { get; private set; }

    public Task<IReadOnlyList<Match>> GetLatestAsync(MatchFilter filter, CancellationToken cancellationToken)
    {
        LastFilter = filter;
        return Task.FromResult<IReadOnlyList<Match>>([]);
    }

    public Task<Match?> GetByIdAsync(int matchId, CancellationToken cancellationToken) =>
        Task.FromResult<Match?>(null);
}

internal sealed class FakeReplayParser(ReplayParseResult result) : IReplayParser
{
    public int Calls { get; private set; }

    public Task<ReplayParseResult> ParseAsync(Stream replay, CancellationToken cancellationToken)
    {
        Calls++;
        return Task.FromResult(result);
    }
}

/// <summary>An in-memory replay table, with the same "unique file hash" rule as the real one.</summary>
internal sealed class FakeReplayStore : IReplayStore
{
    private int _nextId = 1;

    public List<Replay> Replays { get; } = [];
    public int? LastTake { get; private set; }

    /// <summary>When set, the next AddAsync behaves as if this row (same hash) was saved by another upload just before.</summary>
    public Replay? SavedByAnotherUpload { get; set; }

    public Task<Replay?> GetByHashAsync(string fileHash, CancellationToken cancellationToken) =>
        Task.FromResult(Replays.FirstOrDefault(r => r.FileHash == fileHash));

    public Task<Replay?> GetByIdAsync(int replayId, CancellationToken cancellationToken) =>
        Task.FromResult(Replays.FirstOrDefault(r => r.Id == replayId));

    public Task<IReadOnlyList<Replay>> GetLatestAsync(int take, CancellationToken cancellationToken)
    {
        LastTake = take;
        return Task.FromResult<IReadOnlyList<Replay>>(Replays.Take(take).ToList());
    }

    public Task<bool> AddAsync(Replay replay, CancellationToken cancellationToken)
    {
        if (SavedByAnotherUpload is { } other)
        {
            SavedByAnotherUpload = null;
            Store(other);
        }
        if (Replays.Any(r => r.FileHash == replay.FileHash))
            return Task.FromResult(false);

        Store(replay);
        return Task.FromResult(true);
    }

    public Task RemoveAsync(int replayId, CancellationToken cancellationToken)
    {
        Replays.RemoveAll(r => r.Id == replayId);
        return Task.CompletedTask;
    }

    private void Store(Replay replay)
    {
        replay.Id = _nextId++;
        Replays.Add(replay);
    }
}

internal sealed class FakeReplayFileStore : IReplayFileStore
{
    public Dictionary<string, byte[]> Files { get; } = [];

    public async Task SaveAsync(string fileHash, Stream content, CancellationToken cancellationToken)
    {
        using var copy = new MemoryStream();
        await content.CopyToAsync(copy, cancellationToken);
        Files[fileHash] = copy.ToArray();
    }
}

/// <summary>A clock that always says the same time.</summary>
internal sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => now;
}

internal sealed class FakePlayerStore(params int[] existingPlayerIds) : IPlayerStore
{
    public Task<IReadOnlyList<Player>> GetAllAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<Player>>([]);

    public Task<Player?> GetByIdAsync(int playerId, CancellationToken cancellationToken) =>
        Task.FromResult(existingPlayerIds.Contains(playerId) ? new Player { Id = playerId } : null);

    public Task<bool> ExistsAsync(int playerId, CancellationToken cancellationToken) =>
        Task.FromResult(existingPlayerIds.Contains(playerId));
}
