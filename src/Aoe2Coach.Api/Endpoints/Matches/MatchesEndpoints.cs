using Aoe2Coach.Api.Endpoints.Matches.GetMatchById;
using Aoe2Coach.Api.Endpoints.Matches.GetMatches;

namespace Aoe2Coach.Api.Endpoints.Matches;

public static class MatchesEndpoints
{
    public static void AddMatchesEndpoints(this WebApplication app)
    {
        app
            .MapGroup("api/matches")
            .WithTags("Matches")
            .MapGetMatchesEndpoint()
            .MapGetMatchByIdEndpoint();
    }
}
