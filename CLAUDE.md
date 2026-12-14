# AoE2 Coach – notes for Claude

Practice project (.NET 10, EF Core, SQL Server, React) for Age of Empires II match analytics and,
later, an AI coach. The goal is **learning**: explain trade-offs, keep code readable, and prefer
doing things by hand over "magic" libraries. Human docs: `README.md` (structure, endpoints, roadmap).

## Commands
```powershell
dotnet build                                                     # warnings are errors
dotnet test                                                      # Core unit tests (hand-written fakes, no mocks)
dotnet run --project src/Aoe2Coach.Api --launch-profile http     # API → http://localhost:5194/scalar
cd web; npm run dev                                              # UI  → http://localhost:5173 (proxies /api)
```
- Stop the running API before `dotnet build`, or the DLLs are locked.
- Replay parser (needed by `POST /api/replays/check`), once per machine:
  `cd tools/replay-parser; python -m venv .venv; .venv/Scripts/python -m pip install -r requirements.txt`.
  The API runs `parse_replay.py` as a process per upload (settings: `ReplayParser` in appsettings.json).
- Reset the database: drop `Aoe2Coach` on `localhost` (sqlcmd -E -C). The next API start recreates it,
  runs the scripts and seeds sample data.

## Architecture (hexagonal, modelled on C:\Repository\FAH\FahEvolution.Document.Api)
- `src/Aoe2Coach.Core`: Entities, Models, `Ports/Driven` (interfaces), `Managers` (business rules).
  **No EF Core / ASP.NET references.** Each manager's interface lives in the same file as its class.
- `src/Aoe2Coach.Api`: Endpoints, `Models/Dtos`, `Mappings/DtoMappings.cs`, `Adapters/Driven` (EF Core
  implementations of the ports), `DataAccess` (DbContext, DbUp runner, `Scripts/*.sql`, dev seeder).
- Flow: Endpoint → Manager → Port ← Adapter → SQL Server.
- `web/`: React + TS (Vite). Its types in `web/src/api.ts` mirror the C# DTOs, so keep them in sync.
  `App.tsx` = top menu + page switch; `router.ts` = navigation **by hand** (hash URLs `#/games`, `#/games/12`,
  `#/sample`; links come from `paths`; no router library, decided with the user); `pages/<Name>Page.tsx` one per
  page; `components/` shared pieces (Tile, AgeTimeline, CivWinRateChart); `format.ts` clock/date/labels.

## Conventions (decided with the user, keep them)
- **One folder per endpoint**: `Endpoints/<Feature>/<UseCase>/<UseCase>Endpoint.cs` with an
  `internal static Map<UseCase>Endpoint(this RouteGroupBuilder)` method plus a named private handler.
  `<Feature>Endpoints.cs` creates the group (route + tag) and chains the Map calls.
  Register new features in `Program.cs`.
- Handlers return **`Task<IResult>`** and build responses with **`TypedResults.*`** (not `Results<…>` unions).
  Use a guard clause for null: `if (x is null)` + `return TypedResults.NotFound();` on its own line.
- Handler shape: load → guard (404) → map into a named variable (`var replayDtos = replays.Select(r => r.ToDto()).ToList();`,
  `var overviewDto = overview.ToDto();`) → `return TypedResults.Ok(replayDtos);`.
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

## Status / next ideas (last updated 2026-12-09)
Done: MVP skeleton, refactor to Core + Api, IResult endpoints, all endpoints verified (200/404/400),
frontend working against the refactored API.
- Git: `[001]`, `[002]` (PR #1), `[003]` (PR #2) `[004]` (phase 3 slice 1), `[005]` (handler refactor) and `[006]` (UI pages) are on `main`, pushed to GitHub (ErwinFuentes/Aoe2Coach, public).
  Commit only when the user asks; the user pushes and opens PRs. Branch first, never commit on `main`.
- Phase 0 done (2026-12-02): `.claude/settings.json`, UTC `DateTime` converter, low-sample civs ranked last
  (`CivWinRate.IsLowSample`, < 10 games), React fetch race fixed (AbortController), seeder fixes,
  `tests/Aoe2Coach.Core.Tests` (12 passing).
- Phase 1 parser (done 2026-12-03): `tools/replay-parser/requirements.txt` pins the fork
  `denniske/aoc-mgz` @ `e626ed7b26a2…` (user approved; diff reviewed: parsing only). PyPI mgz 1.8.51 stops at
  save 66.6. Result on the user's 140 replays: 29/29 random-map games read (saves 66.6-68.9, 13 are 1v1);
  the rest are campaign missions, flagged by `parse_replay.py` (`"campaign": true`) except ~7. Reinstalling
  over PyPI mgz needs `pip install --force-reinstall --no-deps -r requirements.txt` (same version number).
  Spike scripts: `tools/replay-spike/`. The user is **Niwer** (profile 2306987, confirmed).
- Phase 2 started (2026-12-03): replay upload + check (US-16). `IReplayParser` port, `ReplayManager.Check`
  rules (1v1, a human, readable version, campaign), `PythonReplayParser` adapter (process per file, JSON on
  stdout, timeout), `POST /api/replays/check`.
- Phase 2 import (2026-12-07, branch `feature/replay-import`): `0003_replays.sql` = `Replays` (unique SHA-256
  `FileHash`, status Imported/Rejected + problems) + `ReplayParticipants`. Real games are **not** in `Matches`
  (sample data needs Elo, a profile id, a known result and catalog civs/maps). `ReplayManager.ImportAsync`:
  hash → duplicate check → parse → keep raw file (`IReplayFileStore`, `data/replays/<hash>.aoe2record`,
  gitignored) → store; rejected files are re-checked on re-upload. `POST /api/replays` 201/200/422,
  `GET /api/replays`, `GET /api/replays/{id}`; React `MyGames` (multi-file upload, games table, rejected list).
  Parser now also returns `playedAtUtc`, `gameId` (game GUID), `rated`. 31 tests.
  `[003]` merged (PR #2). US-04 filters still open (postponed by the user).
- Phase 3 started (2026-12-08, branch `feature/replay-metrics`), slice 1 = US-05 age-ups + Loom + eAPM.
  `parse_replay.py` reports raw facts only (`ageUps` = mgz `uptimes`, the game's "advanced to" message = **reached**,
  not the click; `research` clicks; `eapm`, null for the AI). Core `Metrics/ReplayMetricsCalculator` (pure,
  `Version` const) → `ParticipantMetrics` (`0004_replay_metrics.sql`, 1:1 with a participant, whole seconds;
  `Replays.MetricsVersion`). Click that counts = last click before reached. **Raise `Version` when a rule
  changes**, then `POST /api/replays/metrics/recalculate` (re-parses stored raw files; idempotent).
  `GET /api/replays/my-averages` (who "me" is = `Coach:ProfileId`; averages per metric only over games where it
  happened, computed in Core). UI: metric columns in "My games", blue/red vs your average. 45 tests.
- Phase 3 slice 2 (2026-12-09, branch `feature/tc-idle-time`) = US-06 TC idle. Spike finding: the replay records
  **clicks, not what the game did**; a villager click without food is recorded although the game refused it, so exact
  idle time is impossible from the file. Decided with the user: a **lower bound** ("at least"). Parser `townCenter` =
  villager/tech clicks on each player's first TC (the building of the first villager click). Core
  `Metrics/TownCenterIdle` simulates the queue (villager 25 s, Loom 25, Town Watch 25, Wheelbarrow 75) and, at the
  Feudal/Castle research start (reached − 130 s / − 160 s, civ bonuses not modelled), drops ghost items queued before
  the age click. Dark = 0 → Feudal reached, Feudal = → Castle reached or game end. `0005_tc_idle.sql`, metrics
  `Version` 2. Averages leave out games shorter than 5 min (`ReplayManager.MinimumGameSecondsForAverages`).
  13 real games imported (12 vs AI + Cliffbound). Spike scripts `tools/replay-spike/tc_queue.py`, `tc_idle_proto.py`.
  Next: US-07 build order; US-08 villager count needs a rethink (unit creation isn't recorded either).
- Study guide for the user: `C:\Work\FAE\Repos\study\claude-ai-study-guide.md` (section 17 = learning
  path tied to this project).

Pending offers (the user hasn't decided yet, so ask before starting):
1. "More professional" repo quick wins on a new branch (2026-12-04): README refresh, LICENSE (MIT),
   `.gitattributes`, `.editorconfig`, GitHub Actions CI, CLAUDE.md cleanup (personal paths/notes →
   `CLAUDE.local.md`), git author email → GitHub noreply address.
   C4 architecture diagrams: parked by the user (2026-12-04), don't bring up again unasked.
2. Project skills: `verify-api` (build → run → hit endpoints) and `new-endpoint` (scaffold per conventions).
3. Exercise: `GET /api/civilizations/{id}/matchups` (civ vs civ win rates). Suggested first coding task.

Later (see README roadmap): ProblemDetails body on 404, tests (xUnit + Testcontainers), replay
ingestion worker (user's own `.aoe2record` files, Python `mgz` parser), coach built from detectors +
templates + ML.NET (**decided: no LLM in the plan**; optional adapter later), Docker, Terraform, CI/CD.
Strategy page: https://claude.ai/artifact/3XTbMbHGudutP5c9yCKaAF
Product plan (user stories US-01..18, estimates, roadmap, architecture, scalability): https://claude.ai/artifact/CJqiiUBsmq8YA36Q2HYJFv
**Project journal (update at the end of every working day)**: https://claude.ai/artifact/CFY2CwEenv9fjDaJoxdMZo
— add a row at the top of the Daily log table, update the Phase tracker status dropdowns, Decisions and Open questions.
