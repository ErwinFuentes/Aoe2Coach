using Aoe2Coach.Api.Mappings;
using Aoe2Coach.Api.Models.Dtos;
using Aoe2Coach.Core.Managers;

namespace Aoe2Coach.Api.Endpoints.Matches.GetMatchById;

internal static class GetMatchByIdEndpoint
{
    internal static RouteGroupBuilder MapGetMatchByIdEndpoint(this RouteGroupBuilder group)
    {
        group.MapGet("{matchId:int}", GetMatchByIdAsync)
            .WithName("GetMatchById")
            .WithSummary("Get match by ID.")
            .WithDescription("A single match with its map, players and civilizations.")
            .Produces<MatchDto>()
            .Produces(StatusCodes.Status404NotFound);

        return group;
    }

    private static async Task<IResult> GetMatchByIdAsync(
        int matchId,
        IMatchManager matchManager,
        CancellationToken cancellationToken)
    {
        var match = await matchManager.GetByIdAsync(matchId, cancellationToken);
        if (match is null)
            return TypedResults.NotFound();

        var matchDto = match.ToDto();

        return TypedResults.Ok(matchDto);
    }
}
