using Aoe2Coach.Api.Endpoints.Stats.GetCivWinRates;
using Aoe2Coach.Api.Endpoints.Stats.GetOverview;

namespace Aoe2Coach.Api.Endpoints.Stats;

public static class StatsEndpoints
{
    public static void AddStatsEndpoints(this WebApplication app)
    {
        app
            .MapGroup("api/stats")
            .WithTags("Stats")
            .MapGetOverviewEndpoint()
            .MapGetCivWinRatesEndpoint();
    }
}
