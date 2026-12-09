using Aoe2Coach.Api.Mappings;
using Aoe2Coach.Api.Models.Dtos;
using Aoe2Coach.Core.Managers;

namespace Aoe2Coach.Api.Endpoints.Replays.GetReplayById;

internal static class GetReplayByIdEndpoint
{
    internal static RouteGroupBuilder MapGetReplayByIdEndpoint(this RouteGroupBuilder group)
    {
        group.MapGet("{replayId:int}", GetReplayByIdAsync)
            .WithName("GetReplayById")
            .WithSummary("Get replay by ID.")
            .WithDescription("One uploaded replay with its players, or the reasons it was rejected.")
            .Produces<ReplayDto>()
            .Produces(StatusCodes.Status404NotFound);

        return group;
    }

    private static async Task<IResult> GetReplayByIdAsync(
        int replayId,
        IReplayManager replayManager,
        CancellationToken cancellationToken)
    {
        var replay = await replayManager.GetByIdAsync(replayId, cancellationToken);
        if (replay is null)
            return TypedResults.NotFound();

        var replayDto = replay.ToDto();

        return TypedResults.Ok(replayDto);
    }
}
