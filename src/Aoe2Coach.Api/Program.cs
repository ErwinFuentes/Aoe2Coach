using Aoe2Coach.Api.Adapters.Driven;
using Aoe2Coach.Api.DataAccess;
using Aoe2Coach.Api.DataAccess.Runners;
using Aoe2Coach.Api.DataAccess.Seeding;
using Aoe2Coach.Api.Endpoints.Catalog;
using Aoe2Coach.Api.Endpoints.Matches;
using Aoe2Coach.Api.Endpoints.Players;
using Aoe2Coach.Api.Endpoints.Replays;
using Aoe2Coach.Api.Endpoints.Replays.GetMyAverages;
using Aoe2Coach.Api.Endpoints.Stats;
using Aoe2Coach.Core.Managers;
using Aoe2Coach.Core.Ports.Driven;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("Aoe2Coach")
    ?? throw new InvalidOperationException("Connection string 'Aoe2Coach' is missing.");

// ---- Data access ----
builder.Services.AddDbContext<AppDbContext>(options => options.UseSqlServer(connectionString));

// ---- Driven adapters (ports implemented with EF Core) ----
builder.Services.AddScoped<IStatsQueries, StatsQueries>();
builder.Services.AddScoped<IMatchStore, MatchStore>();
builder.Services.AddScoped<IPlayerStore, PlayerStore>();
builder.Services.AddScoped<ICatalogStore, CatalogStore>();
builder.Services.AddScoped<IReplayStore, ReplayStore>();

// ---- Replay parser (Python mgz, run as a process) ----
builder.Services.AddOptions<ReplayParserOptions>()
    .Bind(builder.Configuration.GetSection(ReplayParserOptions.Section))
    .PostConfigure(o =>
    {
        // Settings hold paths relative to the project folder; the process needs absolute ones.
        var root = builder.Environment.ContentRootPath;
        o.PythonPath = Path.GetFullPath(o.PythonPath, root);
        o.ScriptPath = Path.GetFullPath(o.ScriptPath, root);
    });
builder.Services.AddSingleton<IReplayParser, PythonReplayParser>();

// ---- Raw replay files (local folder) ----
builder.Services.AddOptions<ReplayStorageOptions>()
    .Bind(builder.Configuration.GetSection(ReplayStorageOptions.Section))
    .Validate(o => !string.IsNullOrWhiteSpace(o.Folder), "ReplayStorage:Folder is missing.")
    .PostConfigure(o =>
    {
        if (!string.IsNullOrWhiteSpace(o.Folder)) o.Folder = Path.GetFullPath(o.Folder, builder.Environment.ContentRootPath);
    })
    .ValidateOnStart();
builder.Services.AddSingleton<IReplayFileStore, FileSystemReplayFileStore>();

// ---- Who "me" is (until there is sign-in, phase 8) ----
builder.Services.AddOptions<CoachOptions>()
    .Bind(builder.Configuration.GetSection(CoachOptions.Section))
    .Validate(o => o.ProfileId > 0, "Coach:ProfileId must be your AoE2 profile id.")
    .ValidateOnStart();

// The real clock; tests pass a fixed one.
builder.Services.AddSingleton(TimeProvider.System);

// ---- Core managers (business rules) ----
builder.Services.AddScoped<IStatsManager, StatsManager>();
builder.Services.AddScoped<IMatchManager, MatchManager>();
builder.Services.AddScoped<IPlayerManager, PlayerManager>();
builder.Services.AddScoped<ICatalogManager, CatalogManager>();
builder.Services.AddScoped<IReplayManager, ReplayManager>();

// ---- HTTP ----
builder.Services.AddValidation();      // validates [AsParameters] records with DataAnnotations -> 400
builder.Services.AddProblemDetails();  // consistent error bodies (RFC 9457)
builder.Services.AddOpenApi();
builder.Services.AddHealthChecks().AddDbContextCheck<AppDbContext>();
builder.Services.AddCors(options => options.AddDefaultPolicy(policy => policy
    .WithOrigins("http://localhost:5173") // Vite dev server
    .AllowAnyHeader()
    .AllowAnyMethod()));

var app = builder.Build();

// First middleware, so it catches exceptions from everything after it (returns a ProblemDetails 500).
app.UseExceptionHandler();

// ---- Database: apply SQL scripts, then (dev only) sample data ----
DbUpRunner.UpdateDatabase(connectionString, createDatabaseIfMissing: app.Environment.IsDevelopment(), app.Logger);

if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();
    await SampleDataSeeder.SeedAsync(scope.ServiceProvider.GetRequiredService<AppDbContext>(), app.Logger);

    app.MapOpenApi();
    app.MapScalarApiReference(); // interactive API docs at /scalar
    app.MapGet("/", () => Results.Redirect("/scalar")).ExcludeFromDescription();
}

app.UseCors();

app.MapHealthChecks("/health");

// ---- Endpoints, grouped by feature ----
app.AddStatsEndpoints();
app.AddMatchesEndpoints();
app.AddPlayersEndpoints();
app.AddCatalogEndpoints();
app.AddReplaysEndpoints();

app.Run();
