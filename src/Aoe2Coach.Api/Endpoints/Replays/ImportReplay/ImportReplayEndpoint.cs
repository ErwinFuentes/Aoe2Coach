using Aoe2Coach.Api.Mappings;
using Aoe2Coach.Api.Models.Dtos;
using Aoe2Coach.Core.Managers;
using Aoe2Coach.Core.Models;

namespace Aoe2Coach.Api.Endpoints.Replays.ImportReplay;

internal static class ImportReplayEndpoint
{
    internal static RouteGroupBuilder MapImportReplayEndpoint(this RouteGroupBuilder group)
    {
        group.MapPost(string.Empty, ImportReplayAsync)
            .WithName("ImportReplay")
            .WithSummary("Upload and import a replay.")
            .WithDescription(
                "Upload one .aoe2record file (multipart/form-data, field 'file'). An accepted 1v1 game is stored " +
                "(201, Location = the new replay). The same file again returns the stored one (200, outcome " +
                "'AlreadyImported'). A game the coach doesn't analyse is kept in the import log with the reasons (422).")
            .Accepts<IFormFile>("multipart/form-data")
            .Produces<ReplayImportDto>(StatusCodes.Status201Created)
            .Produces<ReplayImportDto>()
            .Produces<ReplayImportDto>(StatusCodes.Status422UnprocessableEntity)
            .ProducesValidationProblem()
            // Antiforgery protects cookie-authenticated form posts; this API has no cookies, so it is not needed.
            .DisableAntiforgery();

        return group;
    }

    private static async Task<IResult> ImportReplayAsync(
        HttpRequest request,
        IReplayManager replayManager,
        CancellationToken cancellationToken)
    {
        var upload = await ReplayUpload.ReadAsync(request, cancellationToken);
        if (upload.File is not { } file)
            return upload.Problem!;

        await using var stream = file.OpenReadStream();
        var import = await replayManager.ImportAsync(stream, file.FileName, cancellationToken);
        var importDto = import.ToDto();

        // 400 = the upload itself is wrong (no file, wrong type); 422 = a real replay, but not one the coach analyses.
        return import.Outcome switch
        {
            ReplayImportOutcome.Imported => TypedResults.Created($"/api/replays/{import.Replay.Id}", importDto),
            ReplayImportOutcome.AlreadyImported => TypedResults.Ok(importDto),
            _ => TypedResults.UnprocessableEntity(importDto),
        };
    }
}
