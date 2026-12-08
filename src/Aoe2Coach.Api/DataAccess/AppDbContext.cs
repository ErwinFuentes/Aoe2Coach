using Aoe2Coach.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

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
    public DbSet<Replay> Replays => Set<Replay>();

    // DATETIME2 stores no time zone, so EF reads it back as DateTimeKind.Unspecified and the
    // JSON has no "Z" (the browser then treats it as local time). Every value we store is UTC,
    // so mark it as UTC when reading. When writing, a local time is converted first, so it can't be
    // stored as if it were UTC (hours off). EF applies it to DateTime? columns too (nulls pass through).
    private static readonly ValueConverter<DateTime, DateTime> UtcConverter = new(
        v => v.Kind == DateTimeKind.Local ? v.ToUniversalTime() : v,
        v => DateTime.SpecifyKind(v, DateTimeKind.Utc));

    protected override void OnModelCreating(ModelBuilder builder)
    {
        builder.Entity<Civilization>().ToTable("Civilizations");
        builder.Entity<GameMap>().ToTable("Maps");
        builder.Entity<Player>().ToTable("Players");
        builder.Entity<Match>(entity =>
        {
            entity.ToTable("Matches");
            entity.Property(m => m.PlayedAtUtc).HasConversion(UtcConverter);
        });

        builder.Entity<MatchPlayer>(entity =>
        {
            entity.ToTable("MatchPlayers");
            entity.HasKey(mp => new { mp.MatchId, mp.PlayerId });
            entity.HasOne(mp => mp.Match).WithMany(m => m.Players).HasForeignKey(mp => mp.MatchId);
            entity.HasOne(mp => mp.Player).WithMany(p => p.Matches).HasForeignKey(mp => mp.PlayerId);
            entity.HasOne(mp => mp.Civilization).WithMany().HasForeignKey(mp => mp.CivilizationId);
        });

        builder.Entity<Replay>(entity =>
        {
            entity.ToTable("Replays");
            entity.Property(r => r.FileHash).IsFixedLength().IsUnicode(false); // CHAR(64)
            entity.Property(r => r.GameId).IsUnicode(false);
            entity.Property(r => r.Status).HasConversion<string>().IsUnicode(false); // 'Imported' / 'Rejected'
            entity.Property(r => r.SaveVersion).HasPrecision(6, 2);
            entity.Property(r => r.UploadedAtUtc).HasConversion(UtcConverter);
            entity.Property(r => r.PlayedAtUtc).HasConversion(UtcConverter);
            entity.HasMany(r => r.Participants).WithOne().HasForeignKey(p => p.ReplayId);
        });

        builder.Entity<ReplayParticipant>(entity =>
        {
            entity.ToTable("ReplayParticipants");
            entity.HasKey(p => new { p.ReplayId, p.Number });
            // The number comes from the game, not from SQL Server.
            entity.Property(p => p.Number).ValueGeneratedNever();
            // One-to-one: the metrics row shares the participant's key (ReplayId, Number).
            entity.HasOne(p => p.Metrics).WithOne()
                .HasForeignKey<ParticipantMetrics>(m => new { m.ReplayId, m.Number });
        });

        builder.Entity<ParticipantMetrics>(entity =>
        {
            entity.ToTable("ReplayParticipantMetrics");
            entity.HasKey(m => new { m.ReplayId, m.Number });
        });
    }
}
