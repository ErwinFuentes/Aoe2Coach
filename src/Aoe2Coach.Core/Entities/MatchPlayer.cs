namespace Aoe2Coach.Core.Entities;

/// <summary>Which player played which civ in a match, and the result.</summary>
public class MatchPlayer
{
    public int MatchId { get; set; }
    public Match Match { get; set; } = null!;

    public int PlayerId { get; set; }
    public Player Player { get; set; } = null!;

    public int CivilizationId { get; set; }
    public Civilization Civilization { get; set; } = null!;

    public int Team { get; set; }
    public int EloBefore { get; set; }
    public bool Won { get; set; }
}
