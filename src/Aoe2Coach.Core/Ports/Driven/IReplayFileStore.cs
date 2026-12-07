namespace Aoe2Coach.Core.Ports.Driven;

/// <summary>
/// Keeps the raw replay files, so later phases can read old games again (new metrics, new detectors)
/// without asking the player to upload them a second time.
/// </summary>
public interface IReplayFileStore
{
    /// <summary>Stores the content under its hash. Saving the same hash twice is harmless.</summary>
    Task SaveAsync(string fileHash, Stream content, CancellationToken cancellationToken);
}
