using Aoe2Coach.Api.Endpoints.Players.GetPlayerById;
using Aoe2Coach.Api.Endpoints.Players.GetPlayerCivStats;
using Aoe2Coach.Api.Endpoints.Players.GetPlayerMatches;
using Aoe2Coach.Api.Endpoints.Players.GetPlayers;

namespace Aoe2Coach.Api.Endpoints.Players;

public static class PlayersEndpoints
{
    public static void AddPlayersEndpoints(this WebApplication app)
    {
        app
            .MapGroup("api/players")
            .WithTags("Players")
            .MapGetPlayersEndpoint()
            .MapGetPlayerByIdEndpoint()
            .MapGetPlayerMatchesEndpoint()
            .MapGetPlayerCivStatsEndpoint();
    }
}
