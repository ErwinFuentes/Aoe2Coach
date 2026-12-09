using Aoe2Coach.Api.Mappings;
using Aoe2Coach.Api.Models.Dtos;
using Aoe2Coach.Core.Managers;

namespace Aoe2Coach.Api.Endpoints.Stats.GetOverview;

internal static class GetOverviewEndpoint
{
    internal static RouteGroupBuilder MapGetOverviewEndpoint(this RouteGroupBuilder group)
    {
        group.MapGet("overview", GetOverviewAsync)
            .WithName("GetOverview")
            .WithSummary("Get overview.")
            .WithDescription("Headline numbers: total matches, players, civilizations, maps and average match duration.")
            .Produces<OverviewDto>();

        return group;
    }

    private static async Task<IResult> GetOverviewAsync(
        IStatsManager statsManager,
        CancellationToken cancellationToken)
    {
        var overview = await statsManager.GetOverviewAsync(cancellationToken);
        var overviewDto = overview.ToDto();

        return TypedResults.Ok(overviewDto);
    }
}
