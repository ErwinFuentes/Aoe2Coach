using Aoe2Coach.Api.Mappings;
using Aoe2Coach.Api.Models.Dtos;
using Aoe2Coach.Core.Managers;

namespace Aoe2Coach.Api.Endpoints.Catalog.GetMaps;

internal static class GetMapsEndpoint
{
    internal static RouteGroupBuilder MapGetMapsEndpoint(this RouteGroupBuilder group)
    {
        group.MapGet("maps", GetMapsAsync)
            .WithName("GetMaps")
            .WithSummary("Get all maps.")
            .WithDescription("All map types, sorted by name.")
            .Produces<List<MapDto>>();

        return group;
    }

    private static async Task<IResult> GetMapsAsync(
        ICatalogManager catalogManager,
        CancellationToken cancellationToken)
    {
        var maps = await catalogManager.GetMapsAsync(cancellationToken);
        var mapDtos = maps.Select(m => m.ToDto()).ToList();

        return TypedResults.Ok(mapDtos);
    }
}
