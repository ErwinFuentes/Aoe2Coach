using Aoe2Coach.Api.Mappings;
using Aoe2Coach.Api.Models.Dtos;
using Aoe2Coach.Core.Managers;

namespace Aoe2Coach.Api.Endpoints.Catalog.GetCivilizations;

internal static class GetCivilizationsEndpoint
{
    internal static RouteGroupBuilder MapGetCivilizationsEndpoint(this RouteGroupBuilder group)
    {
        group.MapGet("civilizations", GetCivilizationsAsync)
            .WithName("GetCivilizations")
            .WithSummary("Get all civilizations.")
            .WithDescription("All playable civilizations, sorted by name.")
            .Produces<List<CivilizationDto>>();

        return group;
    }

    private static async Task<IResult> GetCivilizationsAsync(
        ICatalogManager catalogManager,
        CancellationToken cancellationToken)
    {
        var civilizations = await catalogManager.GetCivilizationsAsync(cancellationToken);
        var civilizationDtos = civilizations.Select(c => c.ToDto()).ToList();

        return TypedResults.Ok(civilizationDtos);
    }
}
