using Aoe2Coach.Core.Entities;
using Aoe2Coach.Core.Ports.Driven;

namespace Aoe2Coach.Core.Managers;

public interface ICatalogManager
{
    Task<IReadOnlyList<Civilization>> GetCivilizationsAsync(CancellationToken cancellationToken);

    Task<IReadOnlyList<GameMap>> GetMapsAsync(CancellationToken cancellationToken);
}

public class CatalogManager(ICatalogStore catalogStore) : ICatalogManager
{
    public Task<IReadOnlyList<Civilization>> GetCivilizationsAsync(CancellationToken cancellationToken) =>
        catalogStore.GetCivilizationsAsync(cancellationToken);

    public Task<IReadOnlyList<GameMap>> GetMapsAsync(CancellationToken cancellationToken) =>
        catalogStore.GetMapsAsync(cancellationToken);
}
