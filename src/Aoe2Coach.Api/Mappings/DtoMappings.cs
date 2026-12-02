using Aoe2Coach.Api.Models.Dtos;
using Aoe2Coach.Core.Entities;
using Aoe2Coach.Core.Models;

namespace Aoe2Coach.Api.Mappings;

/// <summary>
/// Hand-written Core -> DTO mappings. Plain code: compile-time checked, easy to debug,
/// and the only place that decides what the API exposes.
/// </summary>
public static class DtoMappings
{
    // ---- Stats ----

    public static OverviewDto ToDto(this Overview overview) => new(
        overview.Matches,
        overview.Players,
        overview.Civilizations,
        overview.Maps,
        AvgDurationMinutes: Math.Round(overview.AvgDurationSeconds / 60, 1));

    public static CivWinRateDto ToDto(this CivWinRate winRate) => new(
        winRate.CivilizationId,
        winRate.Civilization,
        winRate.Specialty,
        winRate.Games,
        winRate.Wins,
        WinRate: Math.Round(winRate.WinRate, 1));

    // ---- Matches ----

    public static MatchDto ToDto(this Match match) => new(
        match.Id,
        match.PlayedAtUtc,
        match.Map.Name,
        DurationMinutes: match.DurationSeconds / 60,
        Players: match.Players
            .OrderBy(mp => mp.Team)
            .Select(mp => mp.ToDto())
            .ToList());

    public static MatchPlayerDto ToDto(this MatchPlayer matchPlayer) => new(
        matchPlayer.PlayerId,
        matchPlayer.Player.Name,
        matchPlayer.Civilization.Name,
        matchPlayer.Team,
        matchPlayer.EloBefore,
        matchPlayer.Won);

    // ---- Catalog ----

    public static PlayerDto ToDto(this Player player) =>
        new(player.Id, player.Name, player.Country, player.CurrentElo);

    public static CivilizationDto ToDto(this Civilization civilization) =>
        new(civilization.Id, civilization.Name, civilization.Specialty);

    public static MapDto ToDto(this GameMap map) =>
        new(map.Id, map.Name);
}
