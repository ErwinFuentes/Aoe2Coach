using Aoe2Coach.Api.DataAccess;
using Aoe2Coach.Core.Entities;
using Aoe2Coach.Core.Ports.Driven;
using Microsoft.EntityFrameworkCore;

namespace Aoe2Coach.Api.Adapters.Driven;

public class PlayerStore(AppDbContext db) : IPlayerStore
{
    public async Task<IReadOnlyList<Player>> GetAllAsync(CancellationToken cancellationToken) =>
        await db.Players
            .AsNoTracking()
            .OrderByDescending(p => p.CurrentElo)
            .ToListAsync(cancellationToken);

    public Task<Player?> GetByIdAsync(int playerId, CancellationToken cancellationToken) =>
        db.Players.AsNoTracking().FirstOrDefaultAsync(p => p.Id == playerId, cancellationToken);

    public Task<bool> ExistsAsync(int playerId, CancellationToken cancellationToken) =>
        db.Players.AnyAsync(p => p.Id == playerId, cancellationToken);
}
