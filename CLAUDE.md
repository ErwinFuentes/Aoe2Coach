# AoE2 Coach – notes for Claude

Practice project (.NET 10, EF Core, SQL Server, React) for Age of Empires II match analytics and,
later, an AI coach. The goal is **learning**: explain trade-offs, keep code readable, and prefer
doing things by hand over "magic" libraries. Human docs: `README.md` (structure, endpoints, roadmap).

## Commands
```powershell
dotnet build                                                     # warnings are errors
dotnet run --project src/Aoe2Coach.Api --launch-profile http     # API → http://localhost:5194/scalar
cd web; npm run dev                                              # UI  → http://localhost:5173 (proxies /api)
```
- Stop the running API before `dotnet build`, or the DLLs are locked.
- Reset the database: drop `Aoe2Coach` on `localhost` (sqlcmd -E -C). The next API start recreates it,
  runs the scripts and seeds sample data.

## Architecture (hexagonal, modelled on C:\Repository\FAH\FahEvolution.Document.Api)
- `src/Aoe2Coach.Core`: Entities, Models, `Ports/Driven` (interfaces), `Managers` (business rules).
  **No EF Core / ASP.NET references.** Each manager's interface lives in the same file as its class.
- `src/Aoe2Coach.Api`: Endpoints, `Models/Dtos`, `Mappings/DtoMappings.cs`, `Adapters/Driven` (EF Core
  implementations of the ports), `DataAccess` (DbContext, DbUp runner, `Scripts/*.sql`, dev seeder).
- Flow: Endpoint → Manager → Port ← Adapter → SQL Server.
- `web/`: React + TS (Vite). Its types in `web/src/api.ts` mirror the C# DTOs, so keep them in sync.

## Conventions (decided with the user, keep them)
- **One folder per endpoint**: `Endpoints/<Feature>/<UseCase>/<UseCase>Endpoint.cs` with an
  `internal static Map<UseCase>Endpoint(this RouteGroupBuilder)` method plus a named private handler.
  `<Feature>Endpoints.cs` creates the group (route + tag) and chains the Map calls.
  Register new features in `Program.cs`.
- Handlers return **`Task<IResult>`** and build responses with **`TypedResults.*`** (not `Results<…>` unions).
  Use a ternary for null → `TypedResults.NotFound()`.
- **Declare every response** on the route: `.Produces<T>()`, `.Produces(StatusCodes.Status404NotFound)`,
  `.ProducesValidationProblem()`. Also `WithName`, `WithSummary`, `WithDescription`.
- Query strings bind to a `[AsParameters]` record next to the endpoint. It **must be `public`**, otherwise
  the .NET 10 validation generator ignores its DataAnnotations (`AddValidation()` returns a 400 ProblemDetails).
- Managers return `null` for "not found", and the endpoint maps that to 404.
- Mapping is **hand-written** `ToDto()` extensions. No AutoMapper or Mapperly.
- Data access uses **specific ports/stores** (`IStatsQueries`, `IMatchStore`, …), not a generic repository.
  Read queries use `AsNoTracking()`.
- Always pass the `CancellationToken` down.

## Database
- The schema is owned by **DbUp** scripts in `src/Aoe2Coach.Api/DataAccess/Scripts/NNNN_description.sql`
  (embedded resources, run in name order, tracked in `dbo.SchemaVersions`). **Never edit a script that has
  already run.** Add a new one, then update the entity and `AppDbContext` to match. There are no EF migrations.
- SQL Server 2025 default instance on `localhost`, Windows auth (`appsettings.Development.json`).
- `SampleDataSeeder` (dev only) generates 16 players and 1,500 matches with a fixed random seed.
  Civs and maps come from `0002_seed_reference_data.sql`.

## Tooling gotchas
- Package versions live in `Directory.Packages.props` (central management). `.csproj` files have no versions.
- EF Core must stay on **10.x** (11.x requires net11).
- `nuget.config` clears sources because the machine has an extra global "github" source (NU1507).

## Status / next ideas (last updated 2026-11-26)
Done: MVP skeleton, refactor to Core + Api, IResult endpoints, all endpoints verified (200/404/400),
frontend working against the refactored API.
- Git: repo initialised, **no commits yet** (commit only when the user asks).
- Study guide for the user: `C:\Work\FAE\Repos\study\claude-ai-study-guide.md` (section 17 = learning
  path tied to this project).

Pending offers (the user hasn't decided yet, so ask before starting):
1. First git commit.
2. Project skills: `verify-api` (build → run → hit endpoints) and `new-endpoint` (scaffold per conventions).
3. Exercise: `GET /api/civilizations/{id}/matchups` (civ vs civ win rates). Suggested first coding task.

Later (see README roadmap): ProblemDetails body on 404, tests (xUnit + Testcontainers), real-data
ingestion worker, AI coach, Docker, Terraform, CI/CD.
