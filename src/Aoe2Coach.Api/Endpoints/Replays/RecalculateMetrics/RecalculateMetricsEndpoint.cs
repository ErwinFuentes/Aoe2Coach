using Aoe2Coach.Api.Mappings;
using Aoe2Coach.Api.Models.Dtos;
using Aoe2Coach.Core.Managers;

namespace Aoe2Coach.Api.Endpoints.Replays.RecalculateMetrics;

internal static class RecalculateMetricsEndpoint
{
    internal static RouteGroupBuilder MapRecalculateMetricsEndpoint(this RouteGroupBuilder group)
    {
        group.MapPost("metrics/recalculate", RecalculateMetricsAsync)
            .WithName("RecalculateMetrics")
            .WithSummary("Recalculate metrics from the stored replay files.")
            .WithDescription(
                "Reads the raw file of every imported game whose metrics are missing or were calculated with older " +
                "rules, and stores the new metrics. Games already up to date are skipped, so it is safe to run again. " +
                "Run it after a metrics rule changes (the calculator's version goes up).")
            .Produces<MetricsRecalculationDto>();

        return group;
    }

    private static async Task<IResult> RecalculateMetricsAsync(
        IReplayManager replayManager,
        CancellationToken cancellationToken)
    {
        var result = await replayManager.RecalculateMetricsAsync(cancellationToken);
        var resultDto = result.ToDto();

        return TypedResults.Ok(resultDto);
    }
}
