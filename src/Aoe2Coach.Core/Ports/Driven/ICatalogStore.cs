using Aoe2Coach.Core.Entities;

namespace Aoe2Coach.Core.Ports.Driven;

/// <summary>Reference data that rarely changes.</summary>
public interface ICatalogStore
{
    Task<IReadOnlyList<Civilization>> GetCivilizationsAsync(CancellationToken cancellationToken);

    Task<IReadOnlyList<GameMap>> GetMapsAsync(CancellationToken cancellationToken);
}
