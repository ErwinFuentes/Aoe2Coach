namespace Aoe2Coach.Core.Models;

/// <summary>Headline numbers for the dashboard.</summary>
public sealed record Overview(int Matches, int Players, int Civilizations, int Maps, double AvgDurationSeconds);

/// <summary>Games and wins for one civilization (result of an aggregate query).</summary>
public sealed record CivWinRate(int CivilizationId, string Civilization, string Specialty, int Games, int Wins)
{
    /// <summary>
    /// Below this many games a win rate is mostly luck (1 win in 1 game = 100%),
    /// so it is flagged and ranked after the reliable ones.
    /// </summary>
    public const int MinGamesForReliableRate = 10;

    /// <summary>Win rate as a percentage (0-100).</summary>
    public double WinRate => Games == 0 ? 0 : 100.0 * Wins / Games;

    /// <summary>True when there are too few games to trust <see cref="WinRate"/>.</summary>
    public bool IsLowSample => Games < MinGamesForReliableRate;
}
