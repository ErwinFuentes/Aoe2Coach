using Aoe2Coach.Core.Models;

namespace Aoe2Coach.Core.Metrics;

/// <summary>Seconds a player's first Town Center did nothing, per age. Null = that age wasn't played.</summary>
public sealed record TownCenterIdleTime(double? Dark, double? Feudal);

/// <summary>
/// US-06: how long the first Town Center stood idle in the Dark and Feudal Age.
/// <para>
/// The replay holds clicks, not what the game did. So the TC's queue is simulated: each villager or tech click
/// adds its work time, and every gap with an empty queue is idle time.
/// </para>
/// <para>
/// A click the game refused (not enough food) is still in the file. The simulation then thinks the TC was busy
/// when it wasn't, so the result can only be <b>lower</b> than the truth: it is "at least" this much idle.
/// To stop those ghost clicks from piling up, the queue is corrected at two moments known for sure: the Feudal
/// and Castle research started exactly 130 s / 160 s before the age was reached.
/// </para>
/// Pure (no I/O), like <see cref="ReplayMetricsCalculator"/>.
/// </summary>
public static class TownCenterIdle
{
    public const string Villager = "Villager";

    /// <summary>Work time of the age researches, in seconds. Civ bonuses are not modelled.</summary>
    public const double FeudalResearch = 130, CastleResearch = 160;

    /// <summary>Work time in seconds of what a TC makes before Castle Age. Anything else is ignored.</summary>
    private static readonly Dictionary<string, double> WorkTime = new()
    {
        [Villager] = 25,
        ["Loom"] = 25,
        ["Town Watch"] = 25,
        ["Wheelbarrow"] = 75,
    };

    /// <param name="clicks">One player's clicks on their first TC.</param>
    /// <param name="feudalReached">When Feudal Age was reached; null = never.</param>
    /// <param name="castleReached">When Castle Age was reached; null = never.</param>
    /// <param name="gameEnd">Length of the game: the end of the last age played.</param>
    /// <returns>Null when there is no villager click (the AI, whose clicks aren't recorded).</returns>
    public static TownCenterIdleTime? Calculate(
        IReadOnlyList<TownCenterClick> clicks, double? feudalReached, double? castleReached, double gameEnd)
    {
        if (!clicks.Any(c => c.Item == Villager))
            return null;

        var end = castleReached ?? gameEnd;
        var tc = new SimulatedTownCenter(feudalReached ?? double.MaxValue);

        foreach (var step in Timeline(clicks, feudalReached, castleReached).Where(s => s.Time < end))
        {
            tc.RunUntil(step.Time);
            if (step.Age is { } age)
                tc.StartAgeResearch(step.Until, LastClick(clicks, age, step.Time));
            else
                tc.Queue(step.Time, WorkTime[step.Item!], step.Count);
        }
        tc.RunUntil(end);

        return new TownCenterIdleTime(
            Dark: tc.IdleBefore,
            Feudal: feudalReached is null ? null : tc.IdleAfter);
    }

    /// <summary>The clicks and the two age-research starts, in time order (an age start first on a tie).</summary>
    private static IEnumerable<Step> Timeline(IReadOnlyList<TownCenterClick> clicks, double? feudalReached, double? castleReached)
    {
        var steps = new List<Step>();
        if (feudalReached is { } feudal)
            steps.Add(new Step(feudal - FeudalResearch, Age: "Feudal Age", Until: feudal));
        if (castleReached is { } castle)
            steps.Add(new Step(castle - CastleResearch, Age: "Castle Age", Until: castle));

        // A tech is researched once: a second click is a double click (or a retry after a refused one).
        var techsSeen = new HashSet<string>();
        steps.AddRange(clicks
            .OrderBy(c => c.Seconds)
            .Where(c => WorkTime.ContainsKey(c.Item) && (c.Item == Villager || techsSeen.Add(c.Item)))
            .Select(c => new Step(c.Seconds, Item: c.Item, Count: c.Count)));

        return steps.OrderBy(s => s.Time).ThenBy(s => s.Age is null);
    }

    /// <summary>The age click that went through: the last one up to the research start. Null = none recorded.</summary>
    private static double? LastClick(IReadOnlyList<TownCenterClick> clicks, string age, double researchStart) =>
        clicks.Where(c => c.Item == age && c.Seconds <= researchStart).Select(c => (double?)c.Seconds).Max();

    private sealed record Step(double Time, string? Item = null, int Count = 0, string? Age = null, double Until = 0);

    /// <summary>The TC: what it is working on, what is queued behind it, and the idle time so far.</summary>
    private sealed class SimulatedTownCenter(double feudalReached)
    {
        private readonly Queue<(double ClickedAt, double WorkTime)> queue = new();

        /// <summary>When the current work ends. Earlier than "now" = the TC is free.</summary>
        private double busyUntil;

        public double IdleBefore { get; private set; }
        public double IdleAfter { get; private set; }

        public void Queue(double clickedAt, double workTime, int count)
        {
            for (var i = 0; i < count; i++)
                queue.Enqueue((clickedAt, workTime));
        }

        /// <summary>Lets the TC work through its queue until <paramref name="time"/>, counting the gaps.</summary>
        public void RunUntil(double time)
        {
            while (busyUntil < time)
            {
                if (queue.TryDequeue(out var next))
                {
                    busyUntil += next.WorkTime;
                    continue;
                }
                AddIdle(busyUntil, time);
                busyUntil = time;
            }
        }

        /// <summary>
        /// The age research really started now (130 s / 160 s before <paramref name="reached"/>), so the TC was free then: whatever the
        /// simulation still had running or queued from before the age click are ghosts (refused clicks).
        /// Clicks made after the age click were queued behind the research, so they stay.
        /// </summary>
        public void StartAgeResearch(double reached, double? ageClick)
        {
            var behind = queue.Where(q => ageClick is { } click && q.ClickedAt > click).ToList();
            queue.Clear();
            foreach (var item in behind)
                queue.Enqueue(item);
            busyUntil = reached;
        }

        private void AddIdle(double from, double to)
        {
            IdleBefore += Math.Max(0, Math.Min(to, feudalReached) - from);
            IdleAfter += Math.Max(0, to - Math.Max(from, feudalReached));
        }
    }
}
