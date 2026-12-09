// Typed client for the Aoe2Coach API. Shapes mirror the C# DTOs.

export interface Overview {
  matches: number
  players: number
  civilizations: number
  maps: number
  avgDurationMinutes: number
}

export interface CivWinRate {
  civilizationId: number
  civilization: string
  specialty: string
  games: number
  wins: number
  winRate: number
  /** Too few games to trust the win rate (ranked last by the API). */
  lowSample: boolean
}

export interface NamedItem {
  id: number
  name: string
}

export interface PlayerSummary extends NamedItem {
  country: string | null
  currentElo: number
}

export interface MatchPlayer {
  playerId: number
  player: string
  civilization: string
  team: number
  eloBefore: number
  won: boolean
}

export interface Match {
  id: number
  playedAtUtc: string
  map: string
  durationMinutes: number
  players: MatchPlayer[]
}

export interface ReplayPlayer {
  number: number
  name: string
  civilization: string
  isAi: boolean
  profileId: number | null
  /** null when the replay does not record the result. */
  won: boolean | null
  /** null when not calculated (rejected replay, or not recalculated yet). */
  metrics: PlayerMetrics | null
}

/** Whole seconds of game time. null = didn't happen (age not reached) or not recorded (the AI's clicks).
 *  The TC idle times are a minimum ("at least"): refused clicks look like work in the replay. */
export interface PlayerMetrics {
  loomSeconds: number | null
  feudalClickSeconds: number | null
  feudalSeconds: number | null
  castleClickSeconds: number | null
  castleSeconds: number | null
  imperialClickSeconds: number | null
  imperialSeconds: number | null
  tcIdleDarkSeconds: number | null
  tcIdleFeudalSeconds: number | null
  eapm: number | null
}

/** An average over `games` games: the ones where the metric happened. */
export interface MetricAverage { value: number | null; games: number }

/** Answer of GET /api/replays/my-averages. `profileId` says which player in a game is you. */
export interface MyAverages {
  profileId: number
  games: number
  loomSeconds: MetricAverage
  feudalSeconds: MetricAverage
  castleSeconds: MetricAverage
  imperialSeconds: MetricAverage
  tcIdleDarkSeconds: MetricAverage
  tcIdleFeudalSeconds: MetricAverage
  eapm: MetricAverage
}

export interface MetricsRecalculation { version: number; updated: number; upToDate: number; missingFile: number; unreadable: number }

/** A stored replay: one of your games, or a rejected upload from the import log. */
export interface Replay {
  id: number
  fileName: string
  uploadedAtUtc: string
  status: 'Imported' | 'Rejected'
  /** Why it was rejected, written for the player. Empty when imported. */
  problems: string[]
  gameBuild: number | null
  saveVersion: number | null
  playedAtUtc: string | null
  map: string | null
  durationMinutes: number | null
  /** A ranked (ladder) game. */
  rated: boolean | null
  vsAi: boolean
  players: ReplayPlayer[]
}

/** Answer of POST /api/replays: 201 Imported, 200 AlreadyImported, 422 Rejected. */
export interface ReplayImport {
  outcome: 'Imported' | 'AlreadyImported' | 'Rejected'
  replay: Replay
}

/** An HTTP error from the API. `status` lets the UI tell "API down" (5xx) from "bad request" (4xx). */
export class ApiError extends Error {
  readonly status: number
  constructor(status: number, message: string) {
    super(message)
    this.status = status
  }
}

/** Human-readable message for any error thrown by the api functions. */
export function describeError(e: unknown): string {
  if (e instanceof ApiError) {
    // The Vite proxy answers 502/503/504 when the .NET API is not running; a 500 comes from the API itself.
    return e.status >= 502 && e.status <= 504
      ? `${e.message}. Is the API running on port 5194 (dotnet run)?`
      : e.message
  }
  return `Could not reach the API (${String(e)}). Is dotnet run running on port 5194?`
}

async function get<T>(path: string, signal?: AbortSignal): Promise<T> {
  const res = await fetch(path, { signal })
  if (!res.ok) throw new ApiError(res.status, `${res.status} ${res.statusText} on ${path}`)
  return res.json() as Promise<T>
}

/**
 * Upload a replay. 201, 200 and 422 all carry a ReplayImport (a rejected game is a normal answer, not an error).
 * A 400 carries a ValidationProblem body (no file, wrong type), whose messages are shown as they are.
 */
async function importReplay(file: File): Promise<ReplayImport> {
  const body = new FormData()
  body.append('file', file)
  const res = await fetch('/api/replays', { method: 'POST', body })
  if (res.ok || res.status === 422) return res.json() as Promise<ReplayImport>
  if (res.status === 400) {
    // Our endpoint sends a ValidationProblem; a 400 from Kestrel or the proxy may have no JSON body.
    const problem = (await res.json().catch(() => ({}))) as { errors?: Record<string, string[]> }
    const messages = Object.values(problem.errors ?? {}).flat()
    throw new ApiError(400, messages.join(' ') || 'The upload was rejected.')
  }
  throw new ApiError(res.status, `${res.status} ${res.statusText} on /api/replays`)
}

async function recalculateMetrics(): Promise<MetricsRecalculation> {
  const res = await fetch('/api/replays/metrics/recalculate', { method: 'POST' })
  if (!res.ok) throw new ApiError(res.status, `${res.status} ${res.statusText} on /api/replays/metrics/recalculate`)
  return res.json() as Promise<MetricsRecalculation>
}

function qs(params: Record<string, number | undefined>) {
  const s = new URLSearchParams()
  for (const [k, v] of Object.entries(params)) if (v !== undefined) s.set(k, String(v))
  const str = s.toString()
  return str ? `?${str}` : ''
}

export const api = {
  overview: () => get<Overview>('/api/stats/overview'),
  civWinRates: (mapId?: number, playerId?: number, signal?: AbortSignal) =>
    get<CivWinRate[]>(`/api/stats/civ-winrates${qs({ mapId, playerId })}`, signal),
  maps: () => get<NamedItem[]>('/api/maps'),
  players: () => get<PlayerSummary[]>('/api/players'),
  matches: (playerId?: number, take = 15, signal?: AbortSignal) =>
    get<Match[]>(`/api/matches${qs({ playerId, take })}`, signal),
  replays: (take = 50, signal?: AbortSignal) => get<Replay[]>(`/api/replays${qs({ take })}`, signal),
  /** One game. Throws an ApiError with status 404 when there is no such id. */
  replay: (id: number, signal?: AbortSignal) => get<Replay>(`/api/replays/${id}`, signal),
  importReplay,
  myAverages: (signal?: AbortSignal) => get<MyAverages>('/api/replays/my-averages', signal),
  recalculateMetrics,
}
