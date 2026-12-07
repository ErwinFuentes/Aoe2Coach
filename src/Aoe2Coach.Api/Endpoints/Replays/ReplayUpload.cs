namespace Aoe2Coach.Api.Endpoints.Replays;

/// <summary>
/// Reads and validates the uploaded replay for every replay endpoint, so they all accept the same
/// files and answer a bad upload with the same 400 ValidationProblem.
/// </summary>
internal static class ReplayUpload
{
    private const string Extension = ".aoe2record";
    // Below Kestrel's default request limit (30,000,000 bytes, multipart overhead included), so a large
    // file gets this message instead of Kestrel's 413. Real 1v1 replays are a few MB.
    private const long MaxBytes = 25 * 1024 * 1024;

    private static readonly string SizeMessage = $"The file must be between 1 byte and {MaxBytes / 1024 / 1024} MB.";

    /// <summary>Either the file or the 400 to return; exactly one of them is set.</summary>
    internal sealed record Result(IFormFile? File, IResult? Problem);

    // The form is read by hand instead of binding an IFormFile parameter: a request without a
    // multipart body would otherwise fail inside the binder and surface as a 500, not a 400.
    internal static async Task<Result> ReadAsync(HttpRequest request, CancellationToken cancellationToken)
    {
        if (!request.HasFormContentType)
            return Fail("Send the replay as multipart/form-data in a field named 'file'.");

        IFormCollection form;
        try
        {
            form = await request.ReadFormAsync(cancellationToken);
        }
        catch (BadHttpRequestException ex) when (ex.StatusCode == StatusCodes.Status413PayloadTooLarge)
        {
            return Fail(SizeMessage);
        }
        catch (Exception ex) when (ex is InvalidDataException or BadHttpRequestException)
        {
            return Fail("The upload is not a valid multipart/form-data body.");
        }

        if (form.Files.GetFile("file") is not { } file)
            return Fail("No file was uploaded in the field 'file'.");
        if (!file.FileName.EndsWith(Extension, StringComparison.OrdinalIgnoreCase))
            return Fail($"Upload a {Extension} file.");
        if (file.Length is 0 or > MaxBytes)
            return Fail(SizeMessage);

        return new Result(file, null);
    }

    private static Result Fail(string message) =>
        new(null, TypedResults.ValidationProblem(new Dictionary<string, string[]> { ["file"] = [message] }));
}
