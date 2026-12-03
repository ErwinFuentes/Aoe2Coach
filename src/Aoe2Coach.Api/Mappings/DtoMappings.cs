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
        WinRate: Math.Round(winRate.WinRate, 1),
        LowSample: winRate.IsLowSample);

    // ---- Matches ----

    public static MatchDto ToDto(this Match match) => new(
        match.Id,
        match.PlayedAtUtc,
        match.Map.Name,
        DurationMinutes: (int)Math.Round(match.DurationSeconds / 60.0), // 14:59 -> 15, not 14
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

    // ---- Replays ----

    public static ReplayCheckDto ToDto(this ReplayCheck check) => new(
        check.Accepted,
        check.Problems.ToList(),
        check.VsAi,
        check.Replay.GameBuild,
        check.Replay.SaveVersion,
        check.Replay.Map,
        DurationMinutes: check.Replay.DurationSeconds is { } seconds ? (int)Math.Round(seconds / 60.0) : null,
        check.Replay.Players.Select(p => p.ToDto()).ToList());

    public static ReplayPlayerDto ToDto(this ReplayPlayer player) =>
        new(player.Number, player.Name, player.Civilization, player.IsAi, player.ProfileId, player.Won);
}
