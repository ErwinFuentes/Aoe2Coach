namespace Aoe2Coach.Core.Ports.Driven;

/// <summary>
/// Keeps the raw replay files, so later phases can read old games again (new metrics, new detectors)
/// without asking the player to upload them a second time.
/// </summary>
public interface IReplayFileStore
{
    /// <summary>Stores the content under its hash. Saving the same hash twice is harmless.</summary>
    Task SaveAsync(string fileHash, Stream content, CancellationToken cancellationToken);

    /// <summary>The stored file, or null when it is not there (deleted by hand, other machine). The caller disposes it.</summary>
    Task<Stream?> OpenReadAsync(string fileHash, CancellationToken cancellationToken);
}
