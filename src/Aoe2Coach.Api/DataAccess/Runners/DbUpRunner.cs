using System.Reflection;
using DbUp;

namespace Aoe2Coach.Api.DataAccess.Runners;

/// <summary>
/// Applies the embedded SQL scripts (DataAccess/Scripts/*.sql) that have not run yet.
/// Throws on failure, so the API never starts against a half-migrated database.
/// </summary>
public static class DbUpRunner
{
    public static void UpdateDatabase(string connectionString, bool createDatabaseIfMissing, ILogger logger)
    {
        if (createDatabaseIfMissing)
        {
            EnsureDatabase.For.SqlDatabase(connectionString);
        }

        var upgrader = DeployChanges.To
            .SqlDatabase(connectionString)
            .WithScriptsEmbeddedInAssembly(Assembly.GetExecutingAssembly())
            .WithTransactionPerScript()
            .LogToConsole()
            .Build();

        var scriptsToRun = upgrader.GetScriptsToExecute().Select(s => s.Name).ToList();
        if (scriptsToRun.Count == 0)
        {
            logger.LogInformation("Database is up to date");
            return;
        }

        var result = upgrader.PerformUpgrade();
        if (!result.Successful)
        {
            throw new InvalidOperationException(
                $"Database upgrade failed on script '{result.ErrorScript?.Name}'.", result.Error);
        }

        logger.LogInformation("Applied {Count} database script(s): {Scripts}", scriptsToRun.Count, scriptsToRun);
    }
}
