namespace Aoe2Coach.Core.Entities;

/// <summary>A single played match.</summary>
public class Match
{
    public int Id { get; set; }

    /// <summary>Id in the external source; unique, so imports can be re-run safely.</summary>
    public long ExternalMatchId { get; set; }

    public int MapId { get; set; }
    public GameMap Map { get; set; } = null!;

    public DateTime PlayedAtUtc { get; set; }
    public int DurationSeconds { get; set; }
    public string Leaderboard { get; set; } = string.Empty;

    public List<MatchPlayer> Players { get; set; } = [];
}
