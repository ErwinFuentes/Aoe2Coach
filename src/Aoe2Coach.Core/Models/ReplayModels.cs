namespace Aoe2Coach.Core.Models;

/// <summary>One player as read from a replay file.</summary>
/// <param name="Won">Null when the replay does not record the result (e.g. the game was left early).</param>
/// <param name="Eapm">Effective actions per minute. Null for the AI.</param>
public sealed record ReplayPlayer(
    int Number, string Name, string Civilization, bool IsAi, long? ProfileId, bool? Won, int? Eapm = null);

/// <summary>A player reached an age (the game's own "advanced to" message).</summary>
/// <param name="Age">"Feudal", "Castle" or "Imperial".</param>
public sealed record AgeUp(int Player, string Age, double Seconds);

/// <summary>A research click. Can be a double click or a cancelled research. The AI's clicks are not recorded.</summary>
public sealed record ResearchClick(int Player, string Technology, double Seconds);

/// <summary>
/// A click on the player's first Town Center: <paramref name="Count"/> villagers, or a research (<paramref name="Item"/>
/// = its name, Count 1). Recorded even when the game refused it (not enough food).
/// </summary>
public sealed record TownCenterClick(int Player, string Item, int Count, double Seconds);

/// <summary>
/// What the replay parser could read. When <see cref="Parsed"/> is false only the version fields
/// (if the header start was readable), <see cref="Error"/> and <see cref="IsCampaign"/> are set.
/// </summary>
/// <param name="IsCampaign">The replay is a campaign mission: not a random-map game, so never coached.</param>
/// <param name="PlayedAtUtc">When the game started.</param>
/// <param name="GameId">The game's GUID: the same for every player's recording of one game.</param>
/// <param name="Rated">A ranked (ladder) game.</param>
/// <param name="AgeUps">Null (= none) when the parser didn't report them.</param>
/// <param name="Research">Null (= none) when the parser didn't report them.</param>
/// <param name="TownCenter">Null (= none) when the parser didn't report them.</param>
public sealed record ReplayParseResult(
    bool Parsed,
    string? Error,
    int? GameBuild,
    double? SaveVersion,
    string? Map,
    int? DurationSeconds,
    IReadOnlyList<ReplayPlayer> Players,
    bool IsCampaign = false,
    DateTime? PlayedAtUtc = null,
    string? GameId = null,
    bool? Rated = null,
    IReadOnlyList<AgeUp>? AgeUps = null,
    IReadOnlyList<ResearchClick>? Research = null,
    IReadOnlyList<TownCenterClick>? TownCenter = null)
{
    public static ReplayParseResult Failed(string error, int? gameBuild = null, double? saveVersion = null, bool isCampaign = false) =>
        new(Parsed: false, error, gameBuild, saveVersion, Map: null, DurationSeconds: null, Players: [], isCampaign);
}

/// <summary>Result of checking a replay before analysing it (US-16).</summary>
/// <param name="Problems">Why the replay is rejected, written for the player. Empty = accepted.</param>
public sealed record ReplayCheck(ReplayParseResult Replay, IReadOnlyList<string> Problems)
{
    public bool Accepted => Problems.Count == 0;

    /// <summary>True when the opponent is the computer: win/loss then means "beat the AI".</summary>
    public bool VsAi => Accepted && Replay.Players.Any(p => p.IsAi);
}

public enum ReplayImportOutcome
{
    /// <summary>New, accepted and stored.</summary>
    Imported,

    /// <summary>The same file was imported before; nothing changed.</summary>
    AlreadyImported,

    /// <summary>Not a game the coach analyses. Kept in the import log with the reasons (US-03).</summary>
    Rejected,
}

/// <summary>Result of uploading a replay (US-02): what happened, and the stored row.</summary>
public sealed record ReplayImport(ReplayImportOutcome Outcome, Entities.Replay Replay);
