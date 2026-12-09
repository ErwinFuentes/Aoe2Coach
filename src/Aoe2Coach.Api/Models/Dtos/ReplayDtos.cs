namespace Aoe2Coach.Api.Models.Dtos;

/// <summary>Answer of POST /api/replays/check. A rejected replay is still a 200: the check itself worked.</summary>
public sealed record ReplayCheckDto(
    bool Accepted,
    List<string> Problems,
    bool VsAi,
    int? GameBuild,
    double? SaveVersion,
    string? Map,
    int? DurationMinutes,
    List<ReplayPlayerDto> Players);

/// <param name="Metrics">Null when not calculated (rejected replay, the check endpoint, or not recalculated yet).</param>
public sealed record ReplayPlayerDto(
    int Number, string Name, string Civilization, bool IsAi, long? ProfileId, bool? Won, PlayerMetricsDto? Metrics = null);

/// <summary>Whole seconds of game time. Null = didn't happen (age not reached) or not recorded (the AI's clicks).
/// The TC idle times are a lower bound ("at least").</summary>
public sealed record PlayerMetricsDto(
    int? LoomSeconds,
    int? FeudalClickSeconds,
    int? FeudalSeconds,
    int? CastleClickSeconds,
    int? CastleSeconds,
    int? ImperialClickSeconds,
    int? ImperialSeconds,
    int? TcIdleDarkSeconds,
    int? TcIdleFeudalSeconds,
    int? Eapm);

/// <summary>Average over <paramref name="Games"/> games (the ones where the metric happened).</summary>
public sealed record MetricAverageDto(double? Value, int Games);

/// <summary>Your averages (US-05). <paramref name="ProfileId"/> tells the web app which player in a game is you.</summary>
public sealed record MyAveragesDto(
    long ProfileId,
    int Games,
    MetricAverageDto LoomSeconds,
    MetricAverageDto FeudalSeconds,
    MetricAverageDto CastleSeconds,
    MetricAverageDto ImperialSeconds,
    MetricAverageDto TcIdleDarkSeconds,
    MetricAverageDto TcIdleFeudalSeconds,
    MetricAverageDto Eapm);

/// <summary>Answer of POST /api/replays/metrics/recalculate.</summary>
public sealed record MetricsRecalculationDto(int Version, int Updated, int UpToDate, int MissingFile, int Unreadable);

/// <summary>A stored replay: an imported game, or a rejected upload from the import log.</summary>
/// <param name="Status">"Imported" or "Rejected".</param>
/// <param name="Problems">Why it was rejected. Empty when imported.</param>
public sealed record ReplayDto(
    int Id,
    string FileName,
    DateTime UploadedAtUtc,
    string Status,
    List<string> Problems,
    int? GameBuild,
    double? SaveVersion,
    DateTime? PlayedAtUtc,
    string? Map,
    int? DurationMinutes,
    bool? Rated,
    bool VsAi,
    List<ReplayPlayerDto> Players);

/// <summary>Answer of POST /api/replays.</summary>
/// <param name="Outcome">"Imported", "AlreadyImported" or "Rejected".</param>
public sealed record ReplayImportDto(string Outcome, ReplayDto Replay);
