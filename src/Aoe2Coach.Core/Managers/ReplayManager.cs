using System.Globalization;
using System.Security.Cryptography;
using Aoe2Coach.Core.Entities;
using Aoe2Coach.Core.Metrics;
using Aoe2Coach.Core.Models;
using Aoe2Coach.Core.Ports.Driven;

namespace Aoe2Coach.Core.Managers;

public interface IReplayManager
{
    /// <summary>Parses a replay and says whether the coach can analyse it, and if not, why. Stores nothing.</summary>
    Task<ReplayCheck> CheckAsync(Stream replay, CancellationToken cancellationToken);

    /// <summary>
    /// Checks a replay and stores it (US-02): imported when accepted, kept in the import log with the
    /// reasons when rejected (US-03). The same file is never imported twice.
    /// </summary>
    Task<ReplayImport> ImportAsync(Stream replay, string fileName, CancellationToken cancellationToken);

    /// <summary>Stored replays, newest game first.</summary>
    Task<IReadOnlyList<Replay>> GetLatestAsync(int? take, CancellationToken cancellationToken);

    Task<Replay?> GetByIdAsync(int replayId, CancellationToken cancellationToken);

    /// <summary>
    /// Calculates the metrics again from the stored raw files, for every imported game whose metrics are missing
    /// or were calculated with older rules. Games already up to date are left alone, so running it twice is harmless.
    /// </summary>
    Task<MetricsRecalculation> RecalculateMetricsAsync(CancellationToken cancellationToken);

    /// <summary>A player's averages over their imported games (US-05).</summary>
    Task<MetricAverages> GetAveragesAsync(long profileId, CancellationToken cancellationToken);
}

public class ReplayManager(
    IReplayParser replayParser,
    IReplayStore replayStore,
    IReplayFileStore replayFileStore,
    TimeProvider timeProvider) : IReplayManager
{
    public const int DefaultTake = 50;
    public const int MaxTake = 200;

    public async Task<ReplayCheck> CheckAsync(Stream replay, CancellationToken cancellationToken)
    {
        var result = await replayParser.ParseAsync(replay, cancellationToken);
        return Check(result);
    }

    public async Task<ReplayImport> ImportAsync(Stream replay, string fileName, CancellationToken cancellationToken)
    {
        // The file is read three times (hash, parse, keep), so it is buffered once. Uploads are capped at 25 MB.
        using var buffer = new MemoryStream();
        await replay.CopyToAsync(buffer, cancellationToken);
        var fileHash = Hash(buffer.GetBuffer().AsSpan(0, (int)buffer.Length));

        // Duplicate check first: an imported file costs no parse at all the second time.
        var existing = await replayStore.GetByHashAsync(fileHash, cancellationToken);
        if (existing is { Status: ReplayStatus.Imported })
            return new ReplayImport(ReplayImportOutcome.AlreadyImported, existing);

        buffer.Position = 0;
        var check = await CheckAsync(buffer, cancellationToken);
        // Whole seconds, like the DATETIME2(0) column: the answer then shows the same time a later read does.
        var now = timeProvider.GetUtcNow().UtcDateTime;
        var uploadedAtUtc = now.AddTicks(-(now.Ticks % TimeSpan.TicksPerSecond));
        var stored = ToReplay(check, fileHash, fileName, buffer.Length, uploadedAtUtc);

        if (check.Accepted)
        {
            // File before row: a row without its file would break later phases; a file without a row only wastes disk.
            buffer.Position = 0;
            await replayFileStore.SaveAsync(fileHash, buffer, cancellationToken);
        }

        // A file that was rejected before is checked again: the parser may know its version by now.
        if (existing is not null)
            await replayStore.RemoveAsync(existing.Id, cancellationToken);

        if (!await replayStore.AddAsync(stored, cancellationToken))
        {
            // Another upload of the same file was stored a moment ago: report that one.
            var other = await replayStore.GetByHashAsync(fileHash, cancellationToken)
                ?? throw new InvalidOperationException($"Replay {fileHash} was reported as a duplicate but is not stored.");
            return new ReplayImport(
                other.Status == ReplayStatus.Imported ? ReplayImportOutcome.AlreadyImported : ReplayImportOutcome.Rejected,
                other);
        }

        return new ReplayImport(check.Accepted ? ReplayImportOutcome.Imported : ReplayImportOutcome.Rejected, stored);
    }

    public Task<IReadOnlyList<Replay>> GetLatestAsync(int? take, CancellationToken cancellationToken) =>
        // Business rule: never return an unbounded list.
        replayStore.GetLatestAsync(Math.Clamp(take ?? DefaultTake, 1, MaxTake), cancellationToken);

    public Task<Replay?> GetByIdAsync(int replayId, CancellationToken cancellationToken) =>
        replayStore.GetByIdAsync(replayId, cancellationToken);

    public async Task<MetricsRecalculation> RecalculateMetricsAsync(CancellationToken cancellationToken)
    {
        const int version = ReplayMetricsCalculator.Version;
        var outdated = await replayStore.GetOutdatedMetricsAsync(version, cancellationToken);
        int updated = 0, missingFile = 0, unreadable = 0;

        // One at a time: each parse is a Python process. Fine for one player's games; a worker comes in phase 7.
        foreach (var replay in outdated)
        {
            await using var file = await replayFileStore.OpenReadAsync(replay.FileHash, cancellationToken);
            if (file is null)
            {
                missingFile++;
                continue;
            }

            var parsed = await replayParser.ParseAsync(file, cancellationToken);
            if (!parsed.Parsed)
            {
                unreadable++;
                continue;
            }

            await replayStore.SaveMetricsAsync(replay.Id, version, ReplayMetricsCalculator.Calculate(parsed), cancellationToken);
            updated++;
        }

        var imported = await replayStore.CountImportedAsync(cancellationToken);
        return new MetricsRecalculation(version, updated, imported - outdated.Count, missingFile, unreadable);
    }

    /// <summary>
    /// Games shorter than this are left out of the averages: a game resigned in the first minutes (a bad start,
    /// a restart) says nothing about how you play, and its few seconds of TC idle would pull the average.
    /// </summary>
    public const int MinimumGameSecondsForAverages = 5 * 60;

    public async Task<MetricAverages> GetAveragesAsync(long profileId, CancellationToken cancellationToken) =>
        Averages(await replayStore.GetMetricsByProfileAsync(profileId, MinimumGameSecondsForAverages, cancellationToken));

    /// <summary>Each metric averaged over the games where it happened, so a game without Imperial doesn't count as 0.</summary>
    public static MetricAverages Averages(IReadOnlyList<ParticipantMetrics> games)
    {
        return new MetricAverages(
            games.Count,
            Average(m => m.LoomSeconds),
            Average(m => m.FeudalSeconds),
            Average(m => m.CastleSeconds),
            Average(m => m.ImperialSeconds),
            Average(m => m.TcIdleDarkSeconds),
            Average(m => m.TcIdleFeudalSeconds),
            Average(m => m.Eapm));

        MetricAverage Average(Func<ParticipantMetrics, int?> metric)
        {
            var values = games.Select(metric).OfType<int>().ToList();
            return new MetricAverage(values.Count == 0 ? null : Math.Round(values.Average(), 1), values.Count);
        }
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

    /// <summary>SHA-256 as 64 lowercase hex characters: the identity of a replay file.</summary>
    public static string Hash(ReadOnlySpan<byte> content) => Convert.ToHexStringLower(SHA256.HashData(content));

    /// <summary>The row to store for a checked replay. Pure, so the mapping is testable.</summary>
    public static Replay ToReplay(ReplayCheck check, string fileHash, string fileName, long fileSizeBytes, DateTime uploadedAtUtc)
    {
        var parsed = check.Replay;
        // Only an accepted game is analysed; a rejected one is just a line in the import log.
        var metrics = check.Accepted ? ReplayMetricsCalculator.Calculate(parsed).ToDictionary(m => m.Number) : [];
        return new Replay
        {
            FileHash = fileHash,
            // Lengths match the column sizes in 0003_replays.sql.
            FileName = Cut(Path.GetFileName(fileName), 260),
            FileSizeBytes = fileSizeBytes,
            UploadedAtUtc = uploadedAtUtc,
            Status = check.Accepted ? ReplayStatus.Imported : ReplayStatus.Rejected,
            // One reason per line, so a reason itself (the parser's error text) must not contain line breaks.
            Problems = check.Accepted ? null : Cut(string.Join('\n', check.Problems.Select(p => p.ReplaceLineEndings(" "))), 2000),
            GameBuild = parsed.GameBuild,
            SaveVersion = parsed.SaveVersion is { } save ? Math.Round((decimal)save, 2) : null,
            PlayedAtUtc = parsed.PlayedAtUtc,
            GameId = parsed.GameId is { } id ? Cut(id, 64) : null,
            Map = parsed.Map is { } map ? Cut(map, 80) : null,
            DurationSeconds = parsed.DurationSeconds,
            Rated = parsed.Rated,
            VsAi = check.VsAi,
            MetricsVersion = check.Accepted ? ReplayMetricsCalculator.Version : null,
            Participants = parsed.Players
                .Select(p => new ReplayParticipant
                {
                    Number = p.Number,
                    Name = Cut(p.Name, 100),
                    Civilization = Cut(p.Civilization, 50),
                    IsAi = p.IsAi,
                    ProfileId = p.ProfileId,
                    Won = p.Won,
                    Metrics = metrics.GetValueOrDefault(p.Number),
                })
                .ToList(),
        };
    }

    private static string Cut(string text, int maxLength) => text.Length <= maxLength ? text : text[..maxLength];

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
