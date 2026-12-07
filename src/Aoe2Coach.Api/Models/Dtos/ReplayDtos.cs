namespace Aoe2Coach.Api.Models.Dtos;

/// <summary>Answer of POST /api/replays/check. A rejected replay is still a 200: the check itself worked.</summary>
public sealed record ReplayCheckDto(
    bool Accepted,
    List<string> Problems,
    bool VsAi,
    int? GameBuild,
    double? SaveVersion,
    string? Map,
    int? DurationMinutes,
    List<ReplayPlayerDto> Players);

public sealed record ReplayPlayerDto(int Number, string Name, string Civilization, bool IsAi, long? ProfileId, bool? Won);

/// <summary>A stored replay: an imported game, or a rejected upload from the import log.</summary>
/// <param name="Status">"Imported" or "Rejected".</param>
/// <param name="Problems">Why it was rejected. Empty when imported.</param>
public sealed record ReplayDto(
    int Id,
    string FileName,
    DateTime UploadedAtUtc,
    string Status,
    List<string> Problems,
    int? GameBuild,
    double? SaveVersion,
    DateTime? PlayedAtUtc,
    string? Map,
    int? DurationMinutes,
    bool? Rated,
    bool VsAi,
    List<ReplayPlayerDto> Players);

/// <summary>Answer of POST /api/replays.</summary>
/// <param name="Outcome">"Imported", "AlreadyImported" or "Rejected".</param>
public sealed record ReplayImportDto(string Outcome, ReplayDto Replay);
