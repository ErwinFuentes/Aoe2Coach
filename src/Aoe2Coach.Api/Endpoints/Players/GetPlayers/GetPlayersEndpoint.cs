using Aoe2Coach.Api.Mappings;
using Aoe2Coach.Api.Models.Dtos;
using Aoe2Coach.Core.Managers;

namespace Aoe2Coach.Api.Endpoints.Players.GetPlayers;

internal static class GetPlayersEndpoint
{
    internal static RouteGroupBuilder MapGetPlayersEndpoint(this RouteGroupBuilder group)
    {
        group.MapGet(string.Empty, GetPlayersAsync)
            .WithName("GetPlayers")
            .WithSummary("Get all players.")
            .WithDescription("All players, highest Elo first.")
            .Produces<List<PlayerDto>>();

        return group;
    }

    private static async Task<IResult> GetPlayersAsync(
        IPlayerManager playerManager,
        CancellationToken cancellationToken)
    {
        var players = await playerManager.GetAllAsync(cancellationToken);
        var playerDtos = players.Select(p => p.ToDto()).ToList();

        return TypedResults.Ok(playerDtos);
    }
}
