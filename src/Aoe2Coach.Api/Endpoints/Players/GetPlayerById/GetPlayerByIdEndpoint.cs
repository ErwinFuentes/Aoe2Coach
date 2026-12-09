using Aoe2Coach.Api.Mappings;
using Aoe2Coach.Api.Models.Dtos;
using Aoe2Coach.Core.Managers;
using Microsoft.AspNetCore.Mvc;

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
        if (player is null)
            return TypedResults.NotFound();

        var playerDto = player.ToDto();

        return TypedResults.Ok(playerDto);
    }
}
