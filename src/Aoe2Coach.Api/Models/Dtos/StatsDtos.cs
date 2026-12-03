namespace Aoe2Coach.Api.Models.Dtos;

public sealed record OverviewDto(int Matches, int Players, int Civilizations, int Maps, double AvgDurationMinutes);

public sealed record CivWinRateDto(int CivilizationId, string Civilization, string Specialty, int Games, int Wins, double WinRate, bool LowSample);
