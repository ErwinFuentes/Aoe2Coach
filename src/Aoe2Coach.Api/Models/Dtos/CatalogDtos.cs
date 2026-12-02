namespace Aoe2Coach.Api.Models.Dtos;

public sealed record PlayerDto(int Id, string Name, string? Country, int CurrentElo);

public sealed record CivilizationDto(int Id, string Name, string Specialty);

public sealed record MapDto(int Id, string Name);
