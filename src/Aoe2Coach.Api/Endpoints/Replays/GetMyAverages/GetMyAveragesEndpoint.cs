using Aoe2Coach.Api.Mappings;
using Aoe2Coach.Api.Models.Dtos;
using Aoe2Coach.Core.Managers;
using Microsoft.Extensions.Options;

namespace Aoe2Coach.Api.Endpoints.Replays.GetMyAverages;

/// <summary>Settings section "Coach": who "me" is, until there is sign-in (phase 8).</summary>
public sealed class CoachOptions
{
    public const string Section = "Coach";

    /// <summary>Your AoE2 profile id, as replays record it.</summary>
    public long ProfileId { get; set; }
}

internal static class GetMyAveragesEndpoint
{
    internal static RouteGroupBuilder MapGetMyAveragesEndpoint(this RouteGroupBuilder group)
    {
        group.MapGet("my-averages", GetMyAveragesAsync)
            .WithName("GetMyAverages")
            .WithSummary("Get your average age-up times and eAPM.")
            .WithDescription(
                "Your averages over your imported games (US-05): Loom, Feudal, Castle and Imperial times in seconds " +
                "and eAPM. Each metric counts only the games where it happened, and says how many those are. " +
                "'You' is the profile id in the Coach settings.")
            .Produces<MyAveragesDto>();

        return group;
    }

    private static async Task<IResult> GetMyAveragesAsync(
        IReplayManager replayManager,
        IOptions<CoachOptions> options,
        CancellationToken cancellationToken)
    {
        var profileId = options.Value.ProfileId;
        var averages = await replayManager.GetAveragesAsync(profileId, cancellationToken);
        var averagesDto = averages.ToDto(profileId);

        return TypedResults.Ok(averagesDto);
    }
}
