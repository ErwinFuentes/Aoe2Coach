using Aoe2Coach.Api.Mappings;
using Aoe2Coach.Api.Models.Dtos;
using Aoe2Coach.Core.Managers;

namespace Aoe2Coach.Api.Endpoints.Replays.CheckReplay;

internal static class CheckReplayEndpoint
{
    private const string ReplayExtension = ".aoe2record";
    // Below Kestrel's default request limit (30,000,000 bytes, multipart overhead included), so a large
    // file gets this endpoint's message instead of Kestrel's 413. Real 1v1 replays are a few MB.
    private const long MaxReplayBytes = 25 * 1024 * 1024;

    internal static RouteGroupBuilder MapCheckReplayEndpoint(this RouteGroupBuilder group)
    {
        group.MapPost("check", CheckReplayAsync)
            .WithName("CheckReplay")
            .WithSummary("Check an uploaded replay.")
            .WithDescription(
                "Upload one .aoe2record file (multipart/form-data, field 'file'). Says whether the coach can " +
                "analyse it (supported game version, 1v1, a human player) and what it contains. Nothing is stored yet.")
            .Accepts<IFormFile>("multipart/form-data")
            .Produces<ReplayCheckDto>()
            .ProducesValidationProblem()
            // Antiforgery protects cookie-authenticated form posts; this API has no cookies, so it is not needed.
            .DisableAntiforgery();

        return group;
    }

    // The form is read by hand instead of binding an IFormFile parameter: a request without a
    // multipart body would otherwise fail inside the binder and surface as a 500, not a 400.
    private static async Task<IResult> CheckReplayAsync(
        HttpRequest request,
        IReplayManager replayManager,
        CancellationToken cancellationToken)
    {
        if (!request.HasFormContentType)
            return FileProblem("Send the replay as multipart/form-data in a field named 'file'.");

        IFormCollection form;
        try
        {
            form = await request.ReadFormAsync(cancellationToken);
        }
        catch (BadHttpRequestException ex) when (ex.StatusCode == StatusCodes.Status413PayloadTooLarge)
        {
            return FileProblem(SizeMessage);
        }
        catch (Exception ex) when (ex is InvalidDataException or BadHttpRequestException)
        {
            return FileProblem("The upload is not a valid multipart/form-data body.");
        }
        if (form.Files.GetFile("file") is not { } file)
            return FileProblem("No file was uploaded in the field 'file'.");

        if (!file.FileName.EndsWith(ReplayExtension, StringComparison.OrdinalIgnoreCase))
            return FileProblem($"Upload a {ReplayExtension} file.");
        if (file.Length is 0 or > MaxReplayBytes)
            return FileProblem(SizeMessage);

        await using var stream = file.OpenReadStream();
        var check = await replayManager.CheckAsync(stream, cancellationToken);

        return TypedResults.Ok(check.ToDto());
    }

    private static readonly string SizeMessage = $"The file must be between 1 byte and {MaxReplayBytes / 1024 / 1024} MB.";

    private static IResult FileProblem(string message) =>
        TypedResults.ValidationProblem(new Dictionary<string, string[]> { ["file"] = [message] });
}
