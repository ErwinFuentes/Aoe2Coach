using Aoe2Coach.Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace Aoe2Coach.Api.DataAccess;

/// <summary>
/// EF Core is used only to query and save data. The schema is owned by the SQL scripts
/// in DataAccess/Scripts (DbUp), so this mapping must match those tables.
/// </summary>
public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Civilization> Civilizations => Set<Civilization>();
    public DbSet<GameMap> Maps => Set<GameMap>();
    public DbSet<Player> Players => Set<Player>();
    public DbSet<Match> Matches => Set<Match>();
    public DbSet<MatchPlayer> MatchPlayers => Set<MatchPlayer>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        builder.Entity<Civilization>().ToTable("Civilizations");
        builder.Entity<GameMap>().ToTable("Maps");
        builder.Entity<Player>().ToTable("Players");
        builder.Entity<Match>(entity =>
        {
            entity.ToTable("Matches");

            // DATETIME2 stores no time zone, so EF reads it back as DateTimeKind.Unspecified and the
            // JSON has no "Z" (the browser then treats it as local time). Every value we store is UTC,
            // so mark it as UTC when reading. When writing, a local time is converted first, so it can't be
            // stored as if it were UTC (hours off).
            entity.Property(m => m.PlayedAtUtc)
                .HasConversion(
                    v => v.Kind == DateTimeKind.Local ? v.ToUniversalTime() : v,
                    v => DateTime.SpecifyKind(v, DateTimeKind.Utc));
        });

        builder.Entity<MatchPlayer>(entity =>
        {
            entity.ToTable("MatchPlayers");
            entity.HasKey(mp => new { mp.MatchId, mp.PlayerId });
            entity.HasOne(mp => mp.Match).WithMany(m => m.Players).HasForeignKey(mp => mp.MatchId);
            entity.HasOne(mp => mp.Player).WithMany(p => p.Matches).HasForeignKey(mp => mp.PlayerId);
            entity.HasOne(mp => mp.Civilization).WithMany().HasForeignKey(mp => mp.CivilizationId);
        });
    }
}
