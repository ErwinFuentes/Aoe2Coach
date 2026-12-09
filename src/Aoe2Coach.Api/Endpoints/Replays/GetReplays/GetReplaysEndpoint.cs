using System.ComponentModel.DataAnnotations;
using Aoe2Coach.Api.Mappings;
using Aoe2Coach.Api.Models.Dtos;
using Aoe2Coach.Core.Managers;

namespace Aoe2Coach.Api.Endpoints.Replays.GetReplays;

/// <summary>Query string: /api/replays?take=20</summary>
public sealed record GetReplaysQuery([property: Range(1, ReplayManager.MaxTake)] int? Take);

internal static class GetReplaysEndpoint
{
    internal static RouteGroupBuilder MapGetReplaysEndpoint(this RouteGroupBuilder group)
    {
        group.MapGet(string.Empty, GetReplaysAsync)
            .WithName("GetReplays")
            .WithSummary("Get uploaded replays.")
            .WithDescription(
                "Your games and the import log in one list (US-02, US-03): imported games and rejected uploads " +
                "with the reasons, newest game first.")
            .Produces<List<ReplayDto>>()
            .ProducesValidationProblem();

        return group;
    }

    private static async Task<IResult> GetReplaysAsync(
        [AsParameters] GetReplaysQuery query,
        IReplayManager replayManager,
        CancellationToken cancellationToken)
    {
        var replays = await replayManager.GetLatestAsync(query.Take, cancellationToken);
        var replayDtos = replays.Select(r => r.ToDto()).ToList();

        return TypedResults.Ok(replayDtos);
    }
}
