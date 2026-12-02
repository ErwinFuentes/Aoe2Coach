using Aoe2Coach.Api.DataAccess;
using Aoe2Coach.Core.Entities;
using Aoe2Coach.Core.Ports.Driven;
using Microsoft.EntityFrameworkCore;

namespace Aoe2Coach.Api.Adapters.Driven;

public class CatalogStore(AppDbContext db) : ICatalogStore
{
    public async Task<IReadOnlyList<Civilization>> GetCivilizationsAsync(CancellationToken cancellationToken) =>
        await db.Civilizations.AsNoTracking().OrderBy(c => c.Name).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<GameMap>> GetMapsAsync(CancellationToken cancellationToken) =>
        await db.Maps.AsNoTracking().OrderBy(m => m.Name).ToListAsync(cancellationToken);
}
