namespace Aoe2Coach.Core.Entities;

/// <summary>
/// One uploaded replay file: an imported game, or a rejected upload kept for the import log (US-03).
/// Real games live here, apart from the sample <see cref="Match"/> data: a replay has no Elo, can be
/// against the AI, can have an unknown result, and can name civs and maps the sample catalog doesn't have.
/// </summary>
public class Replay
{
    public int Id { get; set; }

    /// <summary>SHA-256 of the file, 64 lowercase hex characters. Unique: the same file is never imported twice.</summary>
    public string FileHash { get; set; } = string.Empty;

    public string FileName { get; set; } = string.Empty;
    public long FileSizeBytes { get; set; }
    public DateTime UploadedAtUtc { get; set; }

    public ReplayStatus Status { get; set; }

    /// <summary>Why it was rejected, one reason per line. Null when imported.</summary>
    public string? Problems { get; set; }

    // What the parser read. Null when the file couldn't be read that far.
    public int? GameBuild { get; set; }
    public decimal? SaveVersion { get; set; }
    public DateTime? PlayedAtUtc { get; set; }
    public string? GameId { get; set; }
    public string? Map { get; set; }
    public int? DurationSeconds { get; set; }
    public bool? Rated { get; set; }
    public bool VsAi { get; set; }

    /// <summary>
    /// The <see cref="Metrics.ReplayMetricsCalculator.Version"/> the metrics were calculated with. Null = never.
    /// Lower than the current version = the rules changed since, so the metrics are recalculated from the raw file.
    /// </summary>
    public int? MetricsVersion { get; set; }

    public List<ReplayParticipant> Participants { get; set; } = [];
}

public enum ReplayStatus
{
    Imported,
    Rejected,
}

/// <summary>A player in a replay, as the file names them (no link to the sample <see cref="Player"/> table).</summary>
public class ReplayParticipant
{
    public int ReplayId { get; set; }

    /// <summary>Player number in the game (1–8). Unique within a replay.</summary>
    public int Number { get; set; }

    public string Name { get; set; } = string.Empty;
    public string Civilization { get; set; } = string.Empty;
    public bool IsAi { get; set; }
    public long? ProfileId { get; set; }

    /// <summary>Null when the replay doesn't record the result.</summary>
    public bool? Won { get; set; }

    /// <summary>Null when the metrics were not calculated (rejected replay, or imported before phase 3).</summary>
    public ParticipantMetrics? Metrics { get; set; }
}

/// <summary>
/// What one player did in one game (US-05, US-08), in whole seconds of game time. Calculated from the raw
/// replay by <see cref="Metrics.ReplayMetricsCalculator"/>, so it can always be calculated again.
/// A null means "didn't happen" (age not reached, no Loom) or "not recorded" (the AI's clicks).
/// </summary>
public class ParticipantMetrics
{
    public int ReplayId { get; set; }
    public int Number { get; set; }

    public int? LoomSeconds { get; set; }

    /// <summary>The click that started the research that went through.</summary>
    public int? FeudalClickSeconds { get; set; }

    /// <summary>When the age was reached.</summary>
    public int? FeudalSeconds { get; set; }

    public int? CastleClickSeconds { get; set; }
    public int? CastleSeconds { get; set; }
    public int? ImperialClickSeconds { get; set; }
    public int? ImperialSeconds { get; set; }

    /// <summary>
    /// Seconds the first Town Center was idle in the Dark Age (US-06). A lower bound: see
    /// <see cref="Metrics.TownCenterIdle"/>. Null for the AI (its clicks aren't recorded).
    /// </summary>
    public int? TcIdleDarkSeconds { get; set; }

    /// <summary>The same for the Feudal Age (until Castle Age or the end of the game). Null = Feudal not reached.</summary>
    public int? TcIdleFeudalSeconds { get; set; }

    /// <summary>Effective actions per minute. Null for the AI.</summary>
    public int? Eapm { get; set; }
}
