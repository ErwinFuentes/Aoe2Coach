using Aoe2Coach.Core.Ports.Driven;
using Microsoft.Extensions.Options;

namespace Aoe2Coach.Api.Adapters.Driven;

/// <summary>Settings section "ReplayStorage" in appsettings.</summary>
public sealed class ReplayStorageOptions
{
    public const string Section = "ReplayStorage";

    /// <summary>Folder for the raw replay files (relative paths start at the API project folder).</summary>
    public string Folder { get; set; } = "";
}

/// <summary>
/// Implements <see cref="IReplayFileStore"/> with a local folder: one file per replay, named by its hash
/// (&lt;hash&gt;.aoe2record). Later this could be blob storage without touching Core.
/// </summary>
public sealed class FileSystemReplayFileStore(IOptions<ReplayStorageOptions> options) : IReplayFileStore
{
    public async Task SaveAsync(string fileHash, Stream content, CancellationToken cancellationToken)
    {
        var folder = options.Value.Folder;
        Directory.CreateDirectory(folder);

        var target = Path.Combine(folder, $"{fileHash}.aoe2record");
        if (File.Exists(target))
            return; // same hash = same bytes

        // Write to a temp name, then rename: a crash mid-write never leaves a half file under the real name.
        var temp = Path.Combine(folder, $"{fileHash}.{Guid.NewGuid():N}.tmp");
        try
        {
            await using (var file = File.Create(temp))
                await content.CopyToAsync(file, cancellationToken);
            File.Move(temp, target, overwrite: true);
        }
        finally
        {
            File.Delete(temp); // no error if the move already took it
        }
    }

    public Task<Stream?> OpenReadAsync(string fileHash, CancellationToken cancellationToken)
    {
        var path = Path.Combine(options.Value.Folder, $"{fileHash}.aoe2record");
        Stream? stream = File.Exists(path)
            ? new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, bufferSize: 81920, useAsync: true)
            : null;
        return Task.FromResult(stream);
    }
}
