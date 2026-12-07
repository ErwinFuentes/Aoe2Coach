using Aoe2Coach.Api.DataAccess;
using Aoe2Coach.Core.Entities;
using Aoe2Coach.Core.Ports.Driven;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Aoe2Coach.Api.Adapters.Driven;

public class ReplayStore(AppDbContext db) : IReplayStore
{
    // SQL Server errors for a duplicate key: 2627 = UNIQUE/PRIMARY KEY constraint, 2601 = unique index.
    private static readonly int[] DuplicateKeyErrors = [2627, 2601];
    private const string FileHashConstraint = "UQ_Replays_FileHash"; // named in 0003_replays.sql

    public Task<Replay?> GetByHashAsync(string fileHash, CancellationToken cancellationToken) =>
        WithParticipants().FirstOrDefaultAsync(r => r.FileHash == fileHash, cancellationToken);

    public Task<Replay?> GetByIdAsync(int replayId, CancellationToken cancellationToken) =>
        WithParticipants().FirstOrDefaultAsync(r => r.Id == replayId, cancellationToken);

    public async Task<IReadOnlyList<Replay>> GetLatestAsync(int take, CancellationToken cancellationToken) =>
        await WithParticipants()
            .OrderByDescending(r => r.PlayedAtUtc ?? r.UploadedAtUtc) // rejected files may have no game time
            .ThenByDescending(r => r.Id)
            .Take(take)
            .ToListAsync(cancellationToken);

    public async Task<bool> AddAsync(Replay replay, CancellationToken cancellationToken)
    {
        db.Replays.Add(replay);
        try
        {
            await db.SaveChangesAsync(cancellationToken); // one transaction: the replay and its participants
            return true;
        }
        catch (DbUpdateException e) when (e.InnerException is SqlException sql
            && DuplicateKeyErrors.Contains(sql.Number)
            // Only the file hash means "same file": a duplicate player number (PK_ReplayParticipants) is a real
            // error and must surface as one, not as "already imported".
            && sql.Message.Contains(FileHashConstraint, StringComparison.Ordinal))
        {
            // The UNIQUE constraint on FileHash is the real guard against double imports: the manager's
            // "already stored?" check can't see an upload of the same file that is being saved at this moment.
            db.ChangeTracker.Clear();
            return false;
        }
    }

    public Task RemoveAsync(int replayId, CancellationToken cancellationToken) =>
        // One DELETE statement; ON DELETE CASCADE removes the participants.
        db.Replays.Where(r => r.Id == replayId).ExecuteDeleteAsync(cancellationToken);

    private IQueryable<Replay> WithParticipants() =>
        db.Replays
            .AsNoTracking()
            .Include(r => r.Participants.OrderBy(p => p.Number));
}
