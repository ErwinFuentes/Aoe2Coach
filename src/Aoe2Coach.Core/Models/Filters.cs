namespace Aoe2Coach.Core.Models;

/// <summary>Optional filters for the analytics queries.</summary>
public sealed record StatsFilter(int? MapId = null, int? PlayerId = null);

/// <summary>Filters for listing matches. <see cref="Take"/> is already validated by the manager.</summary>
public sealed record MatchFilter(int? PlayerId, int? MapId, int Take);
