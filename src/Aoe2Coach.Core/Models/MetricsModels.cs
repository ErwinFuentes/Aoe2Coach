namespace Aoe2Coach.Core.Models;

/// <summary>The average of one metric, over the games where it happened (no Imperial = not counted).</summary>
/// <param name="Value">Null when no game has the metric.</param>
public sealed record MetricAverage(double? Value, int Games);

/// <summary>One player's averages over all their imported games (US-05 "compared with my average").</summary>
public sealed record MetricAverages(
    int Games,
    MetricAverage Loom,
    MetricAverage Feudal,
    MetricAverage Castle,
    MetricAverage Imperial,
    MetricAverage TcIdleDark,
    MetricAverage TcIdleFeudal,
    MetricAverage Eapm);

/// <summary>What POST /api/replays/metrics/recalculate did.</summary>
/// <param name="Updated">Games whose metrics were (re)calculated.</param>
/// <param name="UpToDate">Games already at the current version: left alone.</param>
/// <param name="MissingFile">Games whose raw file is gone: can't be recalculated.</param>
/// <param name="Unreadable">Games the parser can no longer read.</param>
public sealed record MetricsRecalculation(int Version, int Updated, int UpToDate, int MissingFile, int Unreadable);
