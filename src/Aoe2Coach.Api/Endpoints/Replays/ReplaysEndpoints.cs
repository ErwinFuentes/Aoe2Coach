using Aoe2Coach.Api.Endpoints.Replays.CheckReplay;
using Aoe2Coach.Api.Endpoints.Replays.GetMyAverages;
using Aoe2Coach.Api.Endpoints.Replays.GetReplayById;
using Aoe2Coach.Api.Endpoints.Replays.GetReplays;
using Aoe2Coach.Api.Endpoints.Replays.ImportReplay;
using Aoe2Coach.Api.Endpoints.Replays.RecalculateMetrics;

namespace Aoe2Coach.Api.Endpoints.Replays;

public static class ReplaysEndpoints
{
    public static void AddReplaysEndpoints(this WebApplication app)
    {
        app
            .MapGroup("api/replays")
            .WithTags("Replays")
            .MapImportReplayEndpoint()
            .MapGetReplaysEndpoint()
            .MapGetReplayByIdEndpoint()
            .MapGetMyAveragesEndpoint()
            .MapRecalculateMetricsEndpoint()
            .MapCheckReplayEndpoint();
    }
}
