using System.ComponentModel.DataAnnotations;
using Aoe2Coach.Api.Mappings;
using Aoe2Coach.Api.Models.Dtos;
using Aoe2Coach.Core.Managers;

namespace Aoe2Coach.Api.Endpoints.Players.GetPlayerMatches;

/// <summary>Query string: /api/players/3/matches?take=20</summary>
public sealed record GetPlayerMatchesQuery([property: Range(1, MatchManager.MaxTake)] int? Take);

internal static class GetPlayerMatchesEndpoint
{
    internal static RouteGroupBuilder MapGetPlayerMatchesEndpoint(this RouteGroupBuilder group)
    {
        group.MapGet("{playerId:int}/matches", GetPlayerMatchesAsync)
            .WithName("GetPlayerMatches")
            .WithSummary("Get matches of a player.")
            .WithDescription("Latest matches of the player, newest first.")
            .Produces<List<MatchDto>>()
            .Produces(StatusCodes.Status404NotFound)
            .ProducesValidationProblem();

        return group;
    }

    private static async Task<IResult> GetPlayerMatchesAsync(
        int playerId,
        [AsParameters] GetPlayerMatchesQuery query,
        IPlayerManager playerManager,
        CancellationToken cancellationToken)
    {
        var matches = await playerManager.GetMatchesAsync(playerId, query.Take, cancellationToken);
        if (matches is null)
            return TypedResults.NotFound();

        var matchDtos = matches.Select(m => m.ToDto()).ToList();

        return TypedResults.Ok(matchDtos);
    }
}
