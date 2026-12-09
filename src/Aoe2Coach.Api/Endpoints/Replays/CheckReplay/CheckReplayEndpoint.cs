using Aoe2Coach.Api.Mappings;
using Aoe2Coach.Api.Models.Dtos;
using Aoe2Coach.Core.Managers;

namespace Aoe2Coach.Api.Endpoints.Replays.CheckReplay;

internal static class CheckReplayEndpoint
{
    internal static RouteGroupBuilder MapCheckReplayEndpoint(this RouteGroupBuilder group)
    {
        group.MapPost("check", CheckReplayAsync)
            .WithName("CheckReplay")
            .WithSummary("Check a replay without storing it.")
            .WithDescription(
                "Upload one .aoe2record file (multipart/form-data, field 'file'). Says whether the coach can " +
                "analyse it (supported game version, 1v1, a human player) and what it contains. Nothing is stored: " +
                "use POST /api/replays to import it.")
            .Accepts<IFormFile>("multipart/form-data")
            .Produces<ReplayCheckDto>()
            .ProducesValidationProblem()
            // Antiforgery protects cookie-authenticated form posts; this API has no cookies, so it is not needed.
            .DisableAntiforgery();

        return group;
    }

    private static async Task<IResult> CheckReplayAsync(
        HttpRequest request,
        IReplayManager replayManager,
        CancellationToken cancellationToken)
    {
        var upload = await ReplayUpload.ReadAsync(request, cancellationToken);
        if (upload.File is not { } file)
            return upload.Problem!;

        await using var stream = file.OpenReadStream();
        var check = await replayManager.CheckAsync(stream, cancellationToken);
        var checkDto = check.ToDto();

        return TypedResults.Ok(checkDto);
    }
}
