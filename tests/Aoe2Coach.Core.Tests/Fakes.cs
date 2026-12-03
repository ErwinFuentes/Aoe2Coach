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
    public Task<ReplayParseResult> ParseAsync(Stream replay, CancellationToken cancellationToken) =>
        Task.FromResult(result);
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
