using Aoe2Coach.Api.Mappings;
using Aoe2Coach.Api.Models.Dtos;
using Aoe2Coach.Core.Managers;

namespace Aoe2Coach.Api.Endpoints.Players.GetPlayerById;

internal static class GetPlayerByIdEndpoint
{
    internal static RouteGroupBuilder MapGetPlayerByIdEndpoint(this RouteGroupBuilder group)
    {
        group.MapGet("{playerId:int}", GetPlayerByIdAsync)
            .WithName("GetPlayerById")
            .WithSummary("Get player by ID.")
            .WithDescription("A single player by its unique identifier.")
            .Produces<PlayerDto>()
            .Produces(StatusCodes.Status404NotFound);

        return group;
    }

    private static async Task<IResult> GetPlayerByIdAsync(
        int playerId,
        IPlayerManager playerManager,
        CancellationToken cancellationToken)
    {
        var player = await playerManager.GetByIdAsync(playerId, cancellationToken);

        return player is null
            ? TypedResults.NotFound()
            : TypedResults.Ok(player.ToDto());
    }
}
