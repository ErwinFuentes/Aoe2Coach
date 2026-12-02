using Aoe2Coach.Api.Endpoints.Catalog.GetCivilizations;
using Aoe2Coach.Api.Endpoints.Catalog.GetMaps;

namespace Aoe2Coach.Api.Endpoints.Catalog;

/// <summary>Reference data: /api/civilizations and /api/maps.</summary>
public static class CatalogEndpoints
{
    public static void AddCatalogEndpoints(this WebApplication app)
    {
        app
            .MapGroup("api")
            .WithTags("Catalog")
            .MapGetCivilizationsEndpoint()
            .MapGetMapsEndpoint();
    }
}
