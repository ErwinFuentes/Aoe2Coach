namespace Aoe2Coach.Core.Models;

/// <summary>Headline numbers for the dashboard.</summary>
public sealed record Overview(int Matches, int Players, int Civilizations, int Maps, double AvgDurationSeconds);

/// <summary>Games and wins for one civilization (result of an aggregate query).</summary>
public sealed record CivWinRate(int CivilizationId, string Civilization, string Specialty, int Games, int Wins)
{
    /// <summary>Win rate as a percentage (0-100).</summary>
    public double WinRate => Games == 0 ? 0 : 100.0 * Wins / Games;
}
