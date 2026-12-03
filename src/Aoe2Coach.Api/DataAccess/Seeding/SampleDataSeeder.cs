using Aoe2Coach.Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace Aoe2Coach.Api.DataAccess.Seeding;

/// <summary>
/// DEV ONLY: generates fake players and matches so the API and UI have data to show.
/// Civilizations and maps come from the 0002 SQL script. This will be replaced by a real
/// ingestion worker that imports matches from a community AoE2 API.
/// </summary>
public static class SampleDataSeeder
{
    private static readonly string[] PlayerNames =
    [
        "SiegeLord", "PalisadeKing", "ScoutRush99", "CastleDropper", "TrebuchetTom",
        "MangoMan", "FastImpQueen", "DrushMaster", "BoarLurer", "MonkConverter",
        "WololoWizard", "HussarHero", "CrossbowCarl", "ElephantEnjoyer", "GoldMinerGus",
        "FishBoomFiona",
    ];

    private static readonly string[] Countries = ["es", "us", "de", "br", "fr", "cn", "vn", "ar"];

    public static async Task SeedAsync(AppDbContext db, ILogger logger, CancellationToken cancellationToken = default)
    {
        // Players are checked too: inserting them again would break UQ_Players_ProfileId.
        if (await db.Matches.AnyAsync(cancellationToken) || await db.Players.AnyAsync(cancellationToken)) return;

        var civilizations = await db.Civilizations.OrderBy(c => c.Id).ToListAsync(cancellationToken);
        var maps = await db.Maps.OrderBy(m => m.Id).ToListAsync(cancellationToken);
        if (civilizations.Count == 0 || maps.Count == 0)
        {
            throw new InvalidOperationException("Reference data is missing. Did the 0002 script run?");
        }

        // Fixed seed => same data on every reset, which makes results reproducible.
        var random = new Random(2026);

        var players = PlayerNames.Select((name, i) => new Player
        {
            ProfileId = 100_000 + i,
            Name = name,
            Country = Countries[random.Next(Countries.Length)],
            CurrentElo = 900 + random.Next(0, 1400),
        }).ToList();

        // A hidden "strength" per civ so the win-rate chart is not flat noise.
        var civStrength = civilizations.ToDictionary(c => c.Id, _ => random.NextDouble() * 0.16 - 0.08);

        var matches = new List<Match>();
        // A fixed start date (not UtcNow) so the dates are also identical on every reset.
        var start = new DateTime(2026, 9, 1, 0, 0, 0, DateTimeKind.Utc);

        for (var i = 0; i < 1500; i++)
        {
            var player1 = players[random.Next(players.Count)];
            Player player2;
            do player2 = players[random.Next(players.Count)]; while (player2 == player1);

            var civ1 = civilizations[random.Next(civilizations.Count)];
            var civ2 = civilizations[random.Next(civilizations.Count)];

            // Elo difference + civ strength decide the win probability.
            var eloEdge = (player1.CurrentElo - player2.CurrentElo) / 1200.0;
            var player1WinChance = Math.Clamp(0.5 + eloEdge + civStrength[civ1.Id] - civStrength[civ2.Id], 0.05, 0.95);
            var player1Won = random.NextDouble() < player1WinChance;

            matches.Add(new Match
            {
                ExternalMatchId = 5_000_000 + i,
                Map = maps[random.Next(maps.Count)],
                PlayedAtUtc = start.AddMinutes(random.Next(0, 90 * 24 * 60)),
                DurationSeconds = random.Next(12 * 60, 55 * 60),
                Leaderboard = "1v1 Random Map",
                Players =
                [
                    new MatchPlayer { Player = player1, Civilization = civ1, Team = 1, EloBefore = player1.CurrentElo + random.Next(-60, 60), Won = player1Won },
                    new MatchPlayer { Player = player2, Civilization = civ2, Team = 2, EloBefore = player2.CurrentElo + random.Next(-60, 60), Won = !player1Won },
                ],
            });
        }

        db.Players.AddRange(players);
        db.Matches.AddRange(matches);
        await db.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Seeded {Players} players and {Matches} sample matches", players.Count, matches.Count);
    }
}
