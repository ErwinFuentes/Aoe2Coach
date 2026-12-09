using Aoe2Coach.Api.Mappings;
using Aoe2Coach.Api.Models.Dtos;
using Aoe2Coach.Core.Managers;
using Aoe2Coach.Core.Models;

namespace Aoe2Coach.Api.Endpoints.Stats.GetCivWinRates;

/// <summary>Query string: /api/stats/civ-winrates?mapId=1&amp;playerId=3</summary>
public sealed record GetCivWinRatesQuery(int? MapId, int? PlayerId);

internal static class GetCivWinRatesEndpoint
{
    internal static RouteGroupBuilder MapGetCivWinRatesEndpoint(this RouteGroupBuilder group)
    {
        group.MapGet("civ-winrates", GetCivWinRatesAsync)
            .WithName("GetCivWinRates")
            .WithSummary("Get win rate by civilization.")
            .WithDescription("Games, wins and win rate per civilization, best first. Optionally filtered by map and/or player.")
            .Produces<List<CivWinRateDto>>();

        return group;
    }

    private static async Task<IResult> GetCivWinRatesAsync(
        [AsParameters] GetCivWinRatesQuery query,
        IStatsManager statsManager,
        CancellationToken cancellationToken)
    {
        var filter = new StatsFilter(query.MapId, query.PlayerId);

        var winRates = await statsManager.GetCivWinRatesAsync(filter, cancellationToken);
        var winRateDtos = winRates.Select(w => w.ToDto()).ToList();

        return TypedResults.Ok(winRateDtos);
    }
}
