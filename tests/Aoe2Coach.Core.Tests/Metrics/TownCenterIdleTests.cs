using Aoe2Coach.Core.Metrics;
using Aoe2Coach.Core.Models;

namespace Aoe2Coach.Core.Tests.Metrics;

// A villager takes 25 s; Feudal research 130 s, Castle 160 s.
public class TownCenterIdleTests
{
    [Fact]
    public void Back_to_back_villagers_leave_no_idle_time()
    {
        var idle = Calculate([Villagers(0, 4)], gameEnd: 100);

        Assert.Equal(0, idle!.Dark);
        Assert.Null(idle.Feudal); // Feudal never reached
    }

    [Fact]
    public void A_gap_with_an_empty_queue_is_idle()
    {
        // Villager 0:00-0:25, then nothing until the next click at 0:40.
        var idle = Calculate([Villagers(0, 1), Villagers(40, 1)], gameEnd: 65);

        Assert.Equal(15, idle!.Dark);
    }

    [Fact]
    public void A_refused_click_hides_idle_time_so_the_result_is_a_lower_bound()
    {
        // At 3:00 the player had 20 food: the game refused the click, but the file has it.
        // Really idle 3:00-3:20; the simulation thinks the TC was busy.
        var idle = Calculate([Villagers(0, 7), Villagers(180, 1), Villagers(200, 1)], gameEnd: 230);

        Assert.Equal(5, idle!.Dark); // only the 2:55-3:00 gap, not the real 20 s more
    }

    [Fact]
    public void Ghost_villagers_are_dropped_when_the_age_research_really_started()
    {
        // Ten villager clicks (250 s of work), but Feudal was reached at 4:20, so the research started at 2:10:
        // the TC was free then. Without the reset the ghosts would hide the idle time after 4:20.
        var idle = Calculate([Villagers(0, 10), Tech(125, "Feudal Age")], feudalReached: 260, gameEnd: 300);

        Assert.Equal(0, idle!.Dark);
        Assert.Equal(40, idle.Feudal); // 4:20-5:00
    }

    [Fact]
    public void Villagers_clicked_after_the_age_wait_behind_the_research()
    {
        // Feudal clicked at 1:40 (researched 1:40-3:50); a villager clicked at 2:00 is made 3:50-4:15.
        var idle = Calculate([Villagers(0, 4), Tech(100, "Feudal Age"), Villagers(120, 1)], feudalReached: 230, gameEnd: 270);

        Assert.Equal(0, idle!.Dark);
        Assert.Equal(15, idle.Feudal); // 4:15-4:30
    }

    [Fact]
    public void Feudal_idle_stops_counting_at_Castle_Age()
    {
        // Feudal 1:40-3:50, nothing queued after, Castle research 5:40-8:20, game goes on to 20:00.
        var idle = Calculate([Villagers(0, 4), Tech(100, "Feudal Age"), Tech(340, "Castle Age")],
            feudalReached: 230, castleReached: 500, gameEnd: 1200);

        Assert.Equal(110, idle!.Feudal); // 3:50-5:40 only
    }

    [Fact]
    public void A_double_click_on_a_tech_counts_once()
    {
        // Villager 0:00-0:25, Loom 0:25-0:50 (clicked twice), idle 0:50-1:00.
        var idle = Calculate([Villagers(0, 1), Tech(25, "Loom"), Tech(25.2, "Loom")], gameEnd: 60);

        Assert.Equal(10, idle!.Dark);
    }

    [Fact]
    public void Without_villager_clicks_there_is_nothing_to_measure()
    {
        // The AI: its clicks are not recorded.
        Assert.Null(Calculate([], feudalReached: 600, gameEnd: 1800));
    }

    [Fact]
    public void The_calculator_stores_whole_seconds_for_me_and_null_for_the_AI()
    {
        var parsed = new ReplayParseResult(true, null, 188329, 68.9, "Arabia", DurationSeconds: 65,
            [new ReplayPlayer(1, "Niwer", "Magyars", false, 2306987, true, 50), new ReplayPlayer(2, "AI", "Goths", true, null, false)],
            TownCenter: [new TownCenterClick(1, "Villager", 1, 0), new TownCenterClick(1, "Villager", 1, 40.4)]);

        var all = ReplayMetricsCalculator.Calculate(parsed);

        Assert.Equal(15, all.Single(m => m.Number == 1).TcIdleDarkSeconds);
        Assert.Null(all.Single(m => m.Number == 2).TcIdleDarkSeconds);
    }

    private static TownCenterIdleTime? Calculate(
        IReadOnlyList<TownCenterClick> clicks, double gameEnd, double? feudalReached = null, double? castleReached = null) =>
        TownCenterIdle.Calculate(clicks, feudalReached, castleReached, gameEnd);

    private static TownCenterClick Villagers(double seconds, int count) => new(1, TownCenterIdle.Villager, count, seconds);

    private static TownCenterClick Tech(double seconds, string name) => new(1, name, 1, seconds);
}
