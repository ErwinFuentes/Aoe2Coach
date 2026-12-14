# AoE2 Coach

A practice project for **match analytics and an AI coach for Age of Empires II**.
It's built with .NET 10, EF Core, SQL Server and React.

> Current stage: **MVP skeleton**. It uses generated sample data (1,500 matches, 20 civs,
> 7 maps, 16 players) so there's something to query and visualize. Real data ingestion,
> AI features and Terraform come in later phases (see the roadmap).

## Structure

Hexagonal (ports & adapters), with one folder per endpoint.

```
Aoe2Coach/
├── Directory.Build.props       # shared settings (net10.0, nullable, warnings as errors)
├── Directory.Packages.props    # central package versions
├── src/
│   ├── Aoe2Coach.Core/         # NO EF / ASP.NET dependencies
│   │   ├── Entities/           # Civilization, GameMap, Player, Match, MatchPlayer
│   │   ├── Models/             # filters + query results (CivWinRate, Overview)
│   │   ├── Ports/Driven/       # interfaces Core needs: IStatsQueries, IMatchStore, IPlayerStore, ICatalogStore
│   │   └── Managers/           # business rules (StatsManager, MatchManager, PlayerManager, CatalogManager)
│   └── Aoe2Coach.Api/
│       ├── Endpoints/<Feature>/<Feature>Endpoints.cs        # route group + list of endpoints
│       ├── Endpoints/<Feature>/<UseCase>/<UseCase>Endpoint.cs  # one endpoint per file
│       ├── Models/Dtos/        # API contracts
│       ├── Mappings/           # hand-written ToDto() extensions
│       ├── Adapters/Driven/    # EF Core implementations of the ports
│       └── DataAccess/         # AppDbContext, DbUp runner, Scripts/*.sql, dev seeder
└── web/                        # React + TypeScript (Vite) dashboard
```

Request flow: `Endpoint → Manager (Core) → Port (Core) ← Adapter (Api, EF Core) → SQL Server`.
Dependencies point inward: Api references Core, Core references nothing.

### Conventions
- Handlers return `Task<IResult>` and build responses with `TypedResults.*` (so tests can cast to `Ok<T>`, `NotFound`…).
- **Every possible response must be declared** on the route with `.Produces<T>()`, `.Produces(404)`,
  `.ProducesValidationProblem()`… With `IResult` the compiler can't check this, so check Scalar
  whenever you add or change an outcome.
- Query strings bind to a `[AsParameters]` record next to the endpoint. DataAnnotations on it
  (e.g. `[Range]`) are validated automatically and return a 400 ProblemDetails.
  The record must be `public`, or the validation source generator ignores it.
- Every handler takes a `CancellationToken` and passes it down.
- Managers return `null` for "not found", and the endpoint turns that into a 404.

### Data model

| Table | Purpose |
|---|---|
| `Civilizations` | Reference data (name, specialty) |
| `Maps` | Reference data |
| `Players` | Ranked players (`ProfileId` = external API id) |
| `Matches` | One row per game (`ExternalMatchId` is unique, so imports can be re-run safely) |
| `MatchPlayers` | Who played which civ in each match, the Elo before the game, and whether they won |

## Prerequisites

- .NET 10 SDK
- SQL Server on `localhost` with Windows authentication. Change the connection string in
  `src/Aoe2Coach.Api/appsettings.Development.json` if yours differs (e.g. `localhost\SQLEXPRESS`).
- Node 20+

## Run it

```powershell
# 1. API: creates the Aoe2Coach database, runs pending SQL scripts and seeds sample data (dev)
dotnet run --project src/Aoe2Coach.Api --launch-profile http
#    → http://localhost:5194/scalar   (interactive API docs)

# 2. Frontend (second terminal)
cd web
npm install
npm run dev
#    → http://localhost:5173
```

You can also call the endpoints from VS / VS Code / Rider with `src/Aoe2Coach.Api/Aoe2Coach.Api.http`.

### Endpoints

| Method | Route | Description |
|---|---|---|
| GET | `/health` | Health check (includes the database) |
| GET | `/api/stats/overview` | Totals (matches, players, avg duration) |
| GET | `/api/stats/civ-winrates?mapId=&playerId=` | Win rate per civ (SQL `GROUP BY` via LINQ) |
| GET | `/api/matches?playerId=&mapId=&take=` | Latest matches (`take` 1-100, default 20) |
| GET | `/api/matches/{id}` | One match (404 if missing) |
| GET | `/api/players` | All players, highest Elo first |
| GET | `/api/players/{id}` | One player |
| GET | `/api/players/{id}/matches?take=` | Latest matches of a player |
| GET | `/api/players/{id}/civ-stats?mapId=` | Win rate per civ for a player |
| GET | `/api/civilizations`, `/api/maps` | Reference data |
| POST | `/api/replays` | Upload a `.aoe2record` (multipart, field `file`): 201 imported, 200 already imported, 422 rejected (kept in the import log), 400 bad upload |
| GET | `/api/replays?take=` | Your games and rejected uploads, newest game first (`take` 1-200, default 50) |
| GET | `/api/replays/{id}` | One uploaded replay with each player's metrics (404 if missing) |
| GET | `/api/replays/my-averages` | Your average Loom / Feudal / Castle / Imperial times, TC idle and eAPM over games of 5+ min (`Coach:ProfileId` in appsettings) |
| POST | `/api/replays/metrics/recalculate` | Recalculate metrics from the stored raw files for games that are missing them or are outdated |
| POST | `/api/replays/check` | Check a replay without storing it |

### Database changes (DbUp)

The schema is plain SQL in `src/Aoe2Coach.Api/DataAccess/Scripts/`. On startup, DbUp runs every
script that hasn't run yet, in name order, and records it in `dbo.SchemaVersions`.

1. Add a new script with the next number, e.g. `0003_add_player_elo_history.sql`.
2. **Never edit a script that has already run.** Fix it with a new script instead.
3. If the change adds or renames columns, update the entity and `AppDbContext` to match.

```powershell
# Reset the database (re-created, re-scripted and re-seeded on the next API start)
sqlcmd -S localhost -E -C -Q "ALTER DATABASE Aoe2Coach SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE Aoe2Coach"
```

### Adding an endpoint (recipe)

1. If you need new data access, add a method to a port in `Core/Ports/Driven`, then implement it in `Api/Adapters/Driven`.
2. Add the business method to the manager in `Core/Managers`.
3. Add the DTO in `Models/Dtos` and a `ToDto()` in `Mappings/DtoMappings.cs`.
4. Create `Endpoints/<Feature>/<UseCase>/<UseCase>Endpoint.cs`, then chain it in `<Feature>Endpoints.cs`.

## Roadmap (practice ideas)

1. **Real data:** a `Worker Service` that watches the AoE2 DE `savegame` folder and imports your own
   `.aoe2record` replays (parsed by a small Python script using `mgz`, called as a process).
   Idempotent on the file hash / `ExternalMatchId`. EF adapters move to a new `Aoe2Coach.Infrastructure`
   project so the API and the Worker can share them.
2. **Testing:** xUnit + Testcontainers (a real SQL Server in Docker) for integration tests.
3. **Analytics in SQL:** views and stored procedures, Elo history, matchup matrix (civ vs. civ),
   indexes, and reading execution plans.
4. **Coach (no LLM):** an `ICoach` port with a `TemplateCoach` adapter.
   - Metrics per game (age-up times, idle Town Center, research timings, APM, unit mix)
   - Detectors (one class per rule) → findings with timestamps, compared against benchmarks
   - Hand-written advice templates; top 3 focus points per game
   - ML.NET: win/loss model with feature importance (what costs *you* games) and k-means openings,
     measured against plain win-vs-loss averages as the baseline
   - Optional later: an LLM adapter behind the same port, only if free-form chat is missed
5. **Docker:** Dockerfiles for the API and web, plus `docker-compose` with SQL Server.
6. **Terraform:**
   - Local stack first, with the `kreuzwerker/docker` provider (free)
   - Then Azure (App Service / Container Apps, Azure SQL, Key Vault) with `dev`/`prod` environments
7. **Architecture evolution:** auth (ASP.NET Identity / Entra ID), CQRS handlers, then split
   the ingestion worker out and connect it via a message broker (RabbitMQ / Service Bus).
8. **CI/CD:** GitHub Actions that build, test and run `terraform plan`.
