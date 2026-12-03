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
