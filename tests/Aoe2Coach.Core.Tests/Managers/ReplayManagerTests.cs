using Aoe2Coach.Core.Entities;
using Aoe2Coach.Core.Managers;
using Aoe2Coach.Core.Metrics;
using Aoe2Coach.Core.Models;

namespace Aoe2Coach.Core.Tests.Managers;

public class ReplayManagerTests
{
    [Fact]
    public void Check_accepts_a_1v1_against_the_ai_and_flags_it()
    {
        var check = ReplayManager.Check(Parsed(Human(1), Ai(2)));

        Assert.True(check.Accepted);
        Assert.Empty(check.Problems);
        Assert.True(check.VsAi);
    }

    [Fact]
    public void Check_accepts_a_1v1_between_humans()
    {
        var check = ReplayManager.Check(Parsed(Human(1), Human(2)));

        Assert.True(check.Accepted);
        Assert.False(check.VsAi);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(4)]
    [InlineData(8)]
    public void Check_rejects_games_that_are_not_1v1(int playerCount)
    {
        var players = Enumerable.Range(1, playerCount).Select(Human).ToArray();

        var check = ReplayManager.Check(Parsed(players));

        Assert.False(check.Accepted);
        Assert.Contains($"{playerCount} players", Assert.Single(check.Problems));
    }

    [Fact]
    public void Check_rejects_a_game_without_a_human()
    {
        var check = ReplayManager.Check(Parsed(Ai(1), Ai(2)));

        Assert.False(check.Accepted);
        Assert.Contains("no human player", Assert.Single(check.Problems));
        Assert.False(check.VsAi); // only meaningful for accepted replays
    }

    [Fact]
    public void Check_explains_an_unsupported_game_version()
    {
        var check = ReplayManager.Check(ReplayParseResult.Failed("could not parse", gameBuild: 188329, saveVersion: 68.9));

        Assert.False(check.Accepted);
        var problem = Assert.Single(check.Problems);
        Assert.Contains("build 188329, save 68.9", problem); // invariant culture: never "68,9"
        Assert.Contains("can't be read yet", problem);
    }

    [Fact]
    public void Check_says_a_campaign_mission_is_not_coached_instead_of_blaming_the_version()
    {
        var check = ReplayManager.Check(ReplayParseResult.Failed("could not parse", 188329, 68.9, isCampaign: true));

        var problem = Assert.Single(check.Problems);
        Assert.Contains("campaign mission", problem);
        Assert.DoesNotContain("version", problem);
    }

    [Fact]
    public void Check_explains_a_file_that_is_not_a_replay()
    {
        var check = ReplayManager.Check(ReplayParseResult.Failed("Not a readable replay file"));

        Assert.Contains("couldn't be read as an Age of Empires II DE replay", Assert.Single(check.Problems));
    }

    [Fact]
    public async Task CheckAsync_checks_what_the_parser_returns()
    {
        var manager = Manager(new FakeReplayParser(Parsed(Human(1))));

        var check = await manager.CheckAsync(Stream.Null, CancellationToken.None);

        Assert.False(check.Accepted);
    }

    // ---- Import (US-02, US-03) ----

    private static readonly DateTimeOffset Now = new(2026, 12, 7, 21, 30, 0, TimeSpan.Zero);
    private static readonly byte[] FileBytes = [1, 2, 3, 4];

    [Fact]
    public async Task ImportAsync_stores_an_accepted_replay_and_keeps_its_file()
    {
        var store = new FakeReplayStore();
        var files = new FakeReplayFileStore();
        var manager = Manager(new FakeReplayParser(Parsed(Human(1), Human(2))), store, files);

        var import = await manager.ImportAsync(new MemoryStream(FileBytes), "game.aoe2record", CancellationToken.None);

        Assert.Equal(ReplayImportOutcome.Imported, import.Outcome);
        var stored = Assert.Single(store.Replays);
        Assert.Same(stored, import.Replay);
        Assert.Equal(ReplayStatus.Imported, stored.Status);
        Assert.Null(stored.Problems);
        Assert.Equal(ReplayManager.Hash(FileBytes), stored.FileHash);
        Assert.Equal("game.aoe2record", stored.FileName);
        Assert.Equal(FileBytes.Length, stored.FileSizeBytes);
        Assert.Equal(Now.UtcDateTime, stored.UploadedAtUtc);
        Assert.Equal(66.6m, stored.SaveVersion);
        Assert.Equal(2, stored.Participants.Count);
        Assert.Equal(FileBytes, files.Files[stored.FileHash]); // the raw file is kept for later phases
    }

    [Fact]
    public async Task ImportAsync_returns_the_stored_replay_for_the_same_file_without_parsing_it_again()
    {
        var parser = new FakeReplayParser(Parsed(Human(1), Human(2)));
        var store = new FakeReplayStore();
        var manager = Manager(parser, store);
        var first = await manager.ImportAsync(new MemoryStream(FileBytes), "game.aoe2record", CancellationToken.None);

        var second = await manager.ImportAsync(new MemoryStream(FileBytes), "renamed.aoe2record", CancellationToken.None);

        Assert.Equal(ReplayImportOutcome.AlreadyImported, second.Outcome);
        Assert.Same(first.Replay, second.Replay);
        Assert.Single(store.Replays);
        Assert.Equal(1, parser.Calls);
    }

    [Fact]
    public async Task ImportAsync_logs_a_rejected_replay_with_its_reasons_but_keeps_no_file()
    {
        var store = new FakeReplayStore();
        var files = new FakeReplayFileStore();
        var manager = Manager(new FakeReplayParser(Parsed(Ai(1), Ai(2), Ai(3))), store, files);

        var import = await manager.ImportAsync(new MemoryStream(FileBytes), "4v4.aoe2record", CancellationToken.None);

        Assert.Equal(ReplayImportOutcome.Rejected, import.Outcome);
        var stored = Assert.Single(store.Replays);
        Assert.Equal(ReplayStatus.Rejected, stored.Status);
        var reasons = stored.Problems!.Split('\n');
        Assert.Equal(2, reasons.Length); // not 1v1, and no human
        Assert.Empty(files.Files);
    }

    [Fact]
    public async Task ImportAsync_checks_a_previously_rejected_file_again()
    {
        // e.g. rejected for its game version, then the parser was updated.
        var store = new FakeReplayStore();
        var rejected = ReplayManager.ToReplay(
            ReplayManager.Check(ReplayParseResult.Failed("unknown version", 188329, 68.9)),
            ReplayManager.Hash(FileBytes), "game.aoe2record", FileBytes.Length, Now.UtcDateTime.AddDays(-1));
        await store.AddAsync(rejected, CancellationToken.None);
        var manager = Manager(new FakeReplayParser(Parsed(Human(1), Ai(2))), store);

        var import = await manager.ImportAsync(new MemoryStream(FileBytes), "game.aoe2record", CancellationToken.None);

        Assert.Equal(ReplayImportOutcome.Imported, import.Outcome);
        Assert.Equal(ReplayStatus.Imported, Assert.Single(store.Replays).Status); // the old rejection is gone
    }

    [Fact]
    public async Task ImportAsync_reports_a_simultaneous_upload_of_the_same_file_as_already_imported()
    {
        var store = new FakeReplayStore();
        var manager = Manager(new FakeReplayParser(Parsed(Human(1), Human(2))), store);
        store.SavedByAnotherUpload = new Replay { FileHash = ReplayManager.Hash(FileBytes), Status = ReplayStatus.Imported };

        var import = await manager.ImportAsync(new MemoryStream(FileBytes), "game.aoe2record", CancellationToken.None);

        Assert.Equal(ReplayImportOutcome.AlreadyImported, import.Outcome);
        Assert.Same(Assert.Single(store.Replays), import.Replay);
    }

    [Fact]
    public void Hash_is_the_lowercase_hex_sha256_of_the_file()
    {
        // Known test vector: SHA-256("abc").
        Assert.Equal(
            "ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad",
            ReplayManager.Hash("abc"u8));
    }

    [Fact]
    public void ToReplay_keeps_one_reason_per_line_even_when_the_parser_error_has_line_breaks()
    {
        var check = ReplayManager.Check(ReplayParseResult.Failed("line one\r\nline two"));

        var replay = ReplayManager.ToReplay(check, "hash", "game.aoe2record", 10, Now.UtcDateTime);

        Assert.Single(replay.Problems!.Split('\n'));
        Assert.Contains("line one line two", replay.Problems);
    }

    [Theory]
    [InlineData(null, ReplayManager.DefaultTake)]
    [InlineData(0, 1)]
    [InlineData(10_000, ReplayManager.MaxTake)]
    public async Task GetLatestAsync_never_asks_for_an_unbounded_list(int? take, int expected)
    {
        var store = new FakeReplayStore();

        await Manager(new FakeReplayParser(Parsed()), store).GetLatestAsync(take, CancellationToken.None);

        Assert.Equal(expected, store.LastTake);
    }

    // ---- Metrics (phase 3) ----

    [Fact]
    public async Task ImportAsync_calculates_the_metrics_of_an_accepted_game()
    {
        var store = new FakeReplayStore();
        var parsed = Parsed(Human(1), Ai(2)) with { AgeUps = [new AgeUp(1, "Feudal", 540)] };

        await Manager(new FakeReplayParser(parsed), store).ImportAsync(new MemoryStream(FileBytes), "game.aoe2record", CancellationToken.None);

        var stored = Assert.Single(store.Replays);
        Assert.Equal(ReplayMetricsCalculator.Version, stored.MetricsVersion);
        Assert.Equal(540, stored.Participants.Single(p => p.Number == 1).Metrics?.FeudalSeconds);
    }

    [Fact]
    public async Task ImportAsync_does_not_calculate_metrics_for_a_rejected_game()
    {
        var store = new FakeReplayStore();

        await Manager(new FakeReplayParser(Parsed(Human(1), Human(2), Human(3))), store)
            .ImportAsync(new MemoryStream(FileBytes), "4v4.aoe2record", CancellationToken.None);

        var stored = Assert.Single(store.Replays);
        Assert.Null(stored.MetricsVersion);
        Assert.All(stored.Participants, p => Assert.Null(p.Metrics));
    }

    [Fact]
    public async Task RecalculateMetricsAsync_updates_only_outdated_games_from_their_stored_files()
    {
        var store = new FakeReplayStore();
        var files = new FakeReplayFileStore();
        var outdated = StoredGame(store, files, "old", metricsVersion: null);
        var current = StoredGame(store, files, "new", metricsVersion: ReplayMetricsCalculator.Version);
        var lost = StoredGame(store, files, "lost", metricsVersion: null);
        files.Files.Remove(lost.FileHash); // the raw file was deleted by hand
        var parser = new FakeReplayParser(Parsed(Human(1), Ai(2)) with { AgeUps = [new AgeUp(1, "Feudal", 540)] });

        var result = await Manager(parser, store, files).RecalculateMetricsAsync(CancellationToken.None);

        Assert.Equal(new MetricsRecalculation(ReplayMetricsCalculator.Version, Updated: 1, UpToDate: 1, MissingFile: 1, Unreadable: 0), result);
        Assert.Equal(1, parser.Calls); // the up-to-date game was not parsed again
        Assert.Equal(ReplayMetricsCalculator.Version, outdated.MetricsVersion);
        Assert.Equal(540, outdated.Participants.Single(p => p.Number == 1).Metrics?.FeudalSeconds);
        Assert.Null(lost.MetricsVersion);
        Assert.Null(current.Participants[0].Metrics);
    }

    [Fact]
    public async Task RecalculateMetricsAsync_counts_a_file_the_parser_can_no_longer_read()
    {
        var store = new FakeReplayStore();
        var files = new FakeReplayFileStore();
        var game = StoredGame(store, files, "old", metricsVersion: null);

        var result = await Manager(new FakeReplayParser(ReplayParseResult.Failed("boom")), store, files)
            .RecalculateMetricsAsync(CancellationToken.None);

        Assert.Equal(1, result.Unreadable);
        Assert.Null(game.MetricsVersion);
    }

    [Fact]
    public void Averages_count_each_metric_only_in_the_games_where_it_happened()
    {
        ParticipantMetrics[] games =
        [
            new() { FeudalSeconds = 540, CastleSeconds = 1200, Eapm = 50 },
            new() { FeudalSeconds = 560, CastleSeconds = null, Eapm = 61 }, // game ended in Feudal
            new() { FeudalSeconds = 551, CastleSeconds = 1250, ImperialSeconds = 2000, Eapm = 55 },
        ];

        var averages = ReplayManager.Averages(games);

        Assert.Equal(3, averages.Games);
        Assert.Equal(new MetricAverage(550.3, 3), averages.Feudal);
        Assert.Equal(new MetricAverage(1225, 2), averages.Castle); // not (1200 + 0 + 1250) / 3
        Assert.Equal(new MetricAverage(2000, 1), averages.Imperial);
        Assert.Equal(new MetricAverage(null, 0), averages.Loom);
        Assert.Equal(new MetricAverage(55.3, 3), averages.Eapm);
    }

    [Fact]
    public async Task Averages_leave_out_games_resigned_in_the_first_minutes()
    {
        var store = new FakeReplayStore();
        Game(durationSeconds: 1500, darkIdle: 10);
        Game(durationSeconds: 240, darkIdle: 91); // resigned at 4:00
        Game(durationSeconds: null, darkIdle: 50); // length unknown: not counted either

        var averages = await Manager(new FakeReplayParser(ReplayParseResult.Failed("unused")), store)
            .GetAveragesAsync(2306987, CancellationToken.None);

        Assert.Equal(1, averages.Games);
        Assert.Equal(new MetricAverage(10, 1), averages.TcIdleDark);

        void Game(int? durationSeconds, int darkIdle) =>
            store.AddAsync(new Replay
            {
                FileHash = Guid.NewGuid().ToString("N"),
                Status = ReplayStatus.Imported,
                DurationSeconds = durationSeconds,
                Participants =
                [
                    new ReplayParticipant { Number = 1, Name = "Niwer", ProfileId = 2306987, Metrics = new() { TcIdleDarkSeconds = darkIdle } },
                ],
            }, CancellationToken.None).GetAwaiter().GetResult();
    }

    private static Replay StoredGame(FakeReplayStore store, FakeReplayFileStore files, string hash, int? metricsVersion)
    {
        var replay = new Replay
        {
            FileHash = hash,
            Status = ReplayStatus.Imported,
            MetricsVersion = metricsVersion,
            Participants = [new ReplayParticipant { Number = 1, Name = "Niwer" }, new ReplayParticipant { Number = 2, Name = "AI" }],
        };
        store.AddAsync(replay, CancellationToken.None).GetAwaiter().GetResult();
        files.Files[hash] = FileBytes;
        return replay;
    }

    private static ReplayManager Manager(FakeReplayParser parser, FakeReplayStore? store = null, FakeReplayFileStore? files = null) =>
        new(parser, store ?? new FakeReplayStore(), files ?? new FakeReplayFileStore(), new FixedTimeProvider(Now));

    private static ReplayParseResult Parsed(params ReplayPlayer[] players) =>
        new(Parsed: true, Error: null, GameBuild: 162286, SaveVersion: 66.6, Map: "Arabia", DurationSeconds: 1500, players);

    private static ReplayPlayer Human(int number) =>
        new(number, $"Player {number}", "Franks", IsAi: false, ProfileId: 1000 + number, Won: null);

    private static ReplayPlayer Ai(int number) =>
        new(number, "AI", "Mongols", IsAi: true, ProfileId: null, Won: null);
}
