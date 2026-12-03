using Aoe2Coach.Core.Models;

namespace Aoe2Coach.Core.Ports.Driven;

/// <summary>
/// Turns a replay file (.aoe2record) into data. Today implemented by calling the Python
/// mgz library; behind this port so the parser can be swapped without touching the rules.
/// </summary>
public interface IReplayParser
{
    /// <summary>Never throws for a bad replay: returns <see cref="ReplayParseResult.Parsed"/> = false instead.</summary>
    Task<ReplayParseResult> ParseAsync(Stream replay, CancellationToken cancellationToken);
}
