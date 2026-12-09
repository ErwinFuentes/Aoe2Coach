using System.ComponentModel.DataAnnotations;
using Aoe2Coach.Api.Mappings;
using Aoe2Coach.Api.Models.Dtos;
using Aoe2Coach.Core.Managers;

namespace Aoe2Coach.Api.Endpoints.Matches.GetMatches;

/// <summary>Query string: /api/matches?playerId=3&amp;mapId=1&amp;take=20</summary>
public sealed record GetMatchesQuery(
    int? PlayerId,
    int? MapId,
    [property: Range(1, MatchManager.MaxTake)] int? Take);

internal static class GetMatchesEndpoint
{
    internal static RouteGroupBuilder MapGetMatchesEndpoint(this RouteGroupBuilder group)
    {
        group.MapGet(string.Empty, GetMatchesAsync)
            .WithName("GetMatches")
            .WithSummary("Get latest matches.")
            .WithDescription("Latest matches, newest first. Optionally filtered by player and/or map.")
            .Produces<List<MatchDto>>()
            .ProducesValidationProblem();

        return group;
    }

    private static async Task<IResult> GetMatchesAsync(
        [AsParameters] GetMatchesQuery query,
        IMatchManager matchManager,
        CancellationToken cancellationToken)
    {
        var matches = await matchManager.GetLatestAsync(query.PlayerId, query.MapId, query.Take, cancellationToken);
        var matchDtos = matches.Select(m => m.ToDto()).ToList();

        return TypedResults.Ok(matchDtos);
    }
}
