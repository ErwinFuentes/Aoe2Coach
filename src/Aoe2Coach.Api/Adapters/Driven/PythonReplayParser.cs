using System.ComponentModel;
using System.Diagnostics;
using System.Text;
using System.Text.Json;
using Aoe2Coach.Core.Models;
using Aoe2Coach.Core.Ports.Driven;
using Microsoft.Extensions.Options;

namespace Aoe2Coach.Api.Adapters.Driven;

/// <summary>Settings section "ReplayParser" in appsettings.</summary>
public sealed class ReplayParserOptions
{
    public const string Section = "ReplayParser";

    /// <summary>python.exe of the venv that has mgz installed (tools/replay-parser/.venv).</summary>
    public string PythonPath { get; set; } = "";

    /// <summary>tools/replay-parser/parse_replay.py</summary>
    public string ScriptPath { get; set; } = "";

    public int TimeoutSeconds { get; set; } = 60;
}

/// <summary>
/// Implements <see cref="IReplayParser"/> by running tools/replay-parser/parse_replay.py as a
/// separate process: the replay is written to a temp file, the script prints one JSON object.
/// A process per file is the simplest bridge between .NET and Python (no Python runtime inside the API).
/// </summary>
public sealed class PythonReplayParser(IOptions<ReplayParserOptions> options, ILogger<PythonReplayParser> logger)
    : IReplayParser
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task<ReplayParseResult> ParseAsync(Stream replay, CancellationToken cancellationToken)
    {
        var settings = options.Value;
        var tempFile = Path.Combine(Path.GetTempPath(), $"aoe2coach-{Guid.NewGuid():N}.aoe2record");
        try
        {
            await using (var file = File.Create(tempFile))
                await replay.CopyToAsync(file, cancellationToken);

            var (exitCode, stdout, stderr) = await RunScriptAsync(settings, tempFile, cancellationToken);

            if (exitCode != 0)
            {
                logger.LogError("Replay parser exited with code {ExitCode}: {Error}", exitCode, stderr);
                return ReplayParseResult.Failed($"The replay parser failed (exit code {exitCode}).");
            }

            ParserOutput? output;
            try
            {
                output = JsonSerializer.Deserialize<ParserOutput>(stdout, JsonOptions);
            }
            catch (JsonException)
            {
                output = null; // e.g. a library printed a warning before the JSON
            }
            if (output is null)
            {
                logger.LogError("Replay parser printed no valid JSON. Stdout: {Stdout} Stderr: {Error}", stdout, stderr);
                return ReplayParseResult.Failed("The replay parser returned an unexpected answer.");
            }
            return output.ToResult();
        }
        catch (TimeoutException)
        {
            return ReplayParseResult.Failed($"Reading the replay took longer than {settings.TimeoutSeconds} s.");
        }
        catch (Win32Exception e)
        {
            // python.exe not found: the venv in tools/replay-parser is a one-time setup step (see CLAUDE.md).
            logger.LogError(e, "Could not start the replay parser '{PythonPath}'.", settings.PythonPath);
            return ReplayParseResult.Failed("The replay parser is not installed on the server.");
        }
        finally
        {
            DeleteTempFile(tempFile);
        }
    }

    private void DeleteTempFile(string path)
    {
        try
        {
            File.Delete(path); // no error if it was never created
        }
        catch (IOException e)
        {
            // Never let cleanup hide the real result; the OS temp folder gets cleaned eventually.
            logger.LogWarning(e, "Could not delete the temp replay {Path}.", path);
        }
    }

    private static async Task<(int ExitCode, string Stdout, string Stderr)> RunScriptAsync(
        ReplayParserOptions settings, string replayPath, CancellationToken cancellationToken)
    {
        var startInfo = new ProcessStartInfo(settings.PythonPath)
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
            StandardOutputEncoding = Encoding.UTF8, // the script writes UTF-8 (player names)
        };
        startInfo.ArgumentList.Add("-I"); // isolated: ignore PYTHON* env vars and the user's site-packages
        startInfo.ArgumentList.Add(settings.ScriptPath);
        startInfo.ArgumentList.Add(replayPath);

        using var process = Process.Start(startInfo)
            ?? throw new InvalidOperationException($"Could not start '{settings.PythonPath}'.");

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(settings.TimeoutSeconds));

        // Read both streams while waiting: a full pipe buffer would otherwise block the script forever.
        var stdout = process.StandardOutput.ReadToEndAsync(timeout.Token);
        var stderr = process.StandardError.ReadToEndAsync(timeout.Token);
        try
        {
            await process.WaitForExitAsync(timeout.Token);
            return (process.ExitCode, await stdout, await stderr);
        }
        catch (OperationCanceledException)
        {
            process.Kill(entireProcessTree: true);
            // Kill only asks; wait so python has released the temp file before it is deleted.
            await process.WaitForExitAsync(CancellationToken.None);
            if (cancellationToken.IsCancellationRequested) throw; // the caller gave up (e.g. request aborted)
            throw new TimeoutException();
        }
    }

    // The JSON contract of parse_replay.py. Kept private: only this adapter knows about it.
    private sealed record ParserOutput(
        bool Ok, string? Error, int? GameBuild, double? SaveVersion,
        string? Map, int? DurationSeconds, List<ParserPlayer>? Players, bool Campaign,
        DateTime? PlayedAtUtc, string? GameId, bool? Rated,
        List<AgeUp>? AgeUps, List<ResearchClick>? Research, List<TownCenterClick>? TownCenter)
    {
        public ReplayParseResult ToResult() => Ok
            ? new ReplayParseResult(
                Parsed: true, Error: null, GameBuild, SaveVersion, Map, DurationSeconds,
                (Players ?? []).Select(p => new ReplayPlayer(p.Number, p.Name, p.Civilization, p.IsAi, p.ProfileId, p.Won, p.Eapm)).ToList(),
                PlayedAtUtc: PlayedAtUtc, GameId: GameId, Rated: Rated,
                AgeUps: AgeUps ?? [], Research: Research ?? [], TownCenter: TownCenter ?? [])
            : ReplayParseResult.Failed(Error ?? "Unknown error.", GameBuild, SaveVersion, Campaign);
    }

    private sealed record ParserPlayer(int Number, string Name, string Civilization, bool IsAi, long? ProfileId, bool? Won, int? Eapm);
}
