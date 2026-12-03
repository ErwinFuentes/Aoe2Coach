using System.Globalization;
using Aoe2Coach.Core.Models;
using Aoe2Coach.Core.Ports.Driven;

namespace Aoe2Coach.Core.Managers;

public interface IReplayManager
{
    /// <summary>Parses a replay and says whether the coach can analyse it, and if not, why.</summary>
    Task<ReplayCheck> CheckAsync(Stream replay, CancellationToken cancellationToken);
}

public class ReplayManager(IReplayParser replayParser) : IReplayManager
{
    public async Task<ReplayCheck> CheckAsync(Stream replay, CancellationToken cancellationToken)
    {
        var result = await replayParser.ParseAsync(replay, cancellationToken);
        return Check(result);
    }

    /// <summary>The rules, kept pure (no I/O) so they are easy to test.</summary>
    public static ReplayCheck Check(ReplayParseResult replay)
    {
        // An unreadable replay has no players to check, so this is the only problem reported.
        if (!replay.Parsed)
            return new ReplayCheck(replay, [DescribeParseFailure(replay)]);

        var problems = new List<string>();

        if (replay.Players.Count != 2)
            problems.Add($"Only 1v1 games are supported for now; this game has {replay.Players.Count} players.");

        if (!replay.Players.Any(p => !p.IsAi))
            problems.Add("This replay has no human player.");

        return new ReplayCheck(replay, problems);
    }

    private static string DescribeParseFailure(ReplayParseResult replay) =>
        replay.IsCampaign
            ? "This is a campaign mission. The coach only analyses random-map 1v1 games."
        : replay.SaveVersion is { } save
            // The header start was readable, so it is a real replay: almost always a game version the parser doesn't know yet.
            // Invariant culture: "68.9", not "68,9" on a Spanish Windows.
            ? string.Create(CultureInfo.InvariantCulture,
                $"This replay's game version (build {replay.GameBuild?.ToString() ?? "?"}, save {save:0.0#}) can't be read yet. Details: {replay.Error}")
            : $"This file couldn't be read as an Age of Empires II DE replay. Details: {replay.Error}";
}
