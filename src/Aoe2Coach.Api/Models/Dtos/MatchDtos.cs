namespace Aoe2Coach.Api.Models.Dtos;

public sealed record MatchDto(int Id, DateTime PlayedAtUtc, string Map, int DurationMinutes, IReadOnlyList<MatchPlayerDto> Players);

public sealed record MatchPlayerDto(int PlayerId, string Player, string Civilization, int Team, int EloBefore, bool Won);
