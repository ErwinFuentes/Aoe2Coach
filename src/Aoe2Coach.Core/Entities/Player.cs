namespace Aoe2Coach.Core.Entities;

/// <summary>A ranked player. <see cref="ProfileId"/> is the id in the external match source.</summary>
public class Player
{
    public int Id { get; set; }
    public long ProfileId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Country { get; set; }
    public int CurrentElo { get; set; }

    public List<MatchPlayer> Matches { get; set; } = [];
}
