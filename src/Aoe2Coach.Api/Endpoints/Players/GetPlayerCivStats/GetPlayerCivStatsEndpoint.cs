using Aoe2Coach.Api.Mappings;
using Aoe2Coach.Api.Models.Dtos;
using Aoe2Coach.Core.Managers;

namespace Aoe2Coach.Api.Endpoints.Players.GetPlayerCivStats;

/// <summary>Query string: /api/players/3/civ-stats?mapId=1</summary>
public sealed record GetPlayerCivStatsQuery(int? MapId);

internal static class GetPlayerCivStatsEndpoint
{
    internal static RouteGroupBuilder MapGetPlayerCivStatsEndpoint(this RouteGroupBuilder group)
    {
        group.MapGet("{playerId:int}/civ-stats", GetPlayerCivStatsAsync)
            .WithName("GetPlayerCivStats")
            .WithSummary("Get civilization stats of a player.")
            .WithDescription("Games, wins and win rate per civilization for this player, best first.")
            .Produces<List<CivWinRateDto>>()
            .Produces(StatusCodes.Status404NotFound);

        return group;
    }

    private static async Task<IResult> GetPlayerCivStatsAsync(
        int playerId,
        [AsParameters] GetPlayerCivStatsQuery query,
        IPlayerManager playerManager,
        CancellationToken cancellationToken)
    {
        var winRates = await playerManager.GetCivStatsAsync(playerId, query.MapId, cancellationToken);
        if (winRates is null)
            return TypedResults.NotFound();

        var winRateDtos = winRates.Select(w => w.ToDto()).ToList();

        return TypedResults.Ok(winRateDtos);
    }
}
