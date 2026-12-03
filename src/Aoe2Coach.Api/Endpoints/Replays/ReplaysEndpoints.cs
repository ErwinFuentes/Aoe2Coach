using Aoe2Coach.Api.Endpoints.Replays.CheckReplay;

namespace Aoe2Coach.Api.Endpoints.Replays;

public static class ReplaysEndpoints
{
    public static void AddReplaysEndpoints(this WebApplication app)
    {
        app
            .MapGroup("api/replays")
            .WithTags("Replays")
            .MapCheckReplayEndpoint();
    }
}
