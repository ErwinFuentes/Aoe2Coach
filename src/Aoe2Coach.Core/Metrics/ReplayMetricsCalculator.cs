using Aoe2Coach.Core.Entities;
using Aoe2Coach.Core.Models;

namespace Aoe2Coach.Core.Metrics;

/// <summary>
/// Turns what the parser read into per-player metrics (US-05 age-ups, Loom, US-06 TC idle, US-08 eAPM).
/// Pure (no I/O), so every rule is a unit test away.
/// </summary>
public static class ReplayMetricsCalculator
{
    /// <summary>
    /// Raise this whenever a rule below changes or a metric is added: every stored game with a lower
    /// version is then calculated again from its raw file (POST /api/replays/metrics/recalculate).
    /// </summary>
    public const int Version = 2; // 2: TC idle time

    public const string Loom = "Loom";

    private static readonly (string Age, string Technology)[] Ages =
        [("Feudal", "Feudal Age"), ("Castle", "Castle Age"), ("Imperial", "Imperial Age")];

    public static List<ParticipantMetrics> Calculate(ReplayParseResult replay)
    {
        var ageUps = replay.AgeUps ?? [];
        var research = replay.Research ?? [];
        var townCenter = replay.TownCenter ?? [];

        return replay.Players
            .Select(player =>
            {
                var clicks = research.Where(r => r.Player == player.Number).ToList();
                var times = Ages
                    .Select(age =>
                    {
                        // The game announces each age once per player; take the first to be safe.
                        double? reached = ageUps
                            .Where(u => u.Player == player.Number && u.Age == age.Age)
                            .Select(u => (double?)u.Seconds)
                            .Min();
                        return (Click: AgeClick(clicks, age.Technology, reached), Reached: reached);
                    })
                    .ToArray();

                var idle = TownCenterIdle.Calculate(
                    townCenter.Where(c => c.Player == player.Number).ToList(),
                    feudalReached: times[0].Reached,
                    castleReached: times[1].Reached,
                    gameEnd: replay.DurationSeconds ?? 0);

                return new ParticipantMetrics
                {
                    Number = player.Number,
                    LoomSeconds = Whole(clicks.Where(c => c.Technology == Loom).Select(c => (double?)c.Seconds).Min()),
                    FeudalClickSeconds = Whole(times[0].Click),
                    FeudalSeconds = Whole(times[0].Reached),
                    CastleClickSeconds = Whole(times[1].Click),
                    CastleSeconds = Whole(times[1].Reached),
                    ImperialClickSeconds = Whole(times[2].Click),
                    ImperialSeconds = Whole(times[2].Reached),
                    TcIdleDarkSeconds = Whole(idle?.Dark),
                    TcIdleFeudalSeconds = Whole(idle?.Feudal),
                    Eapm = player.IsAi ? null : player.Eapm,
                };
            })
            .ToList();
    }

    /// <summary>
    /// The click that counts is the last one before the age was reached: a double click is the same research,
    /// and after a cancel only the new click went through. Not reached (game over first): the last click.
    /// </summary>
    private static double? AgeClick(List<ResearchClick> clicks, string technology, double? reached) =>
        clicks
            .Where(c => c.Technology == technology && (reached is null || c.Seconds <= reached))
            .Select(c => (double?)c.Seconds)
            .Max();

    private static int? Whole(double? seconds) => seconds is { } s ? (int)Math.Round(s) : null;
}
