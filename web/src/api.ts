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
}

/** Answer of POST /api/replays/check. A rejected replay still comes back as 200. */
export interface ReplayCheck {
  accepted: boolean
  /** Why the replay was rejected, written for the player. Empty when accepted. */
  problems: string[]
  vsAi: boolean
  gameBuild: number | null
  saveVersion: number | null
  map: string | null
  durationMinutes: number | null
  players: ReplayPlayer[]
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

/** POST a replay file. A 400 carries a ValidationProblem body, whose messages are shown as they are. */
async function checkReplay(file: File): Promise<ReplayCheck> {
  const body = new FormData()
  body.append('file', file)
  const res = await fetch('/api/replays/check', { method: 'POST', body })
  if (res.status === 400) {
    // Our endpoint sends a ValidationProblem; a 400 from Kestrel or the proxy may have no JSON body.
    const problem = (await res.json().catch(() => ({}))) as { errors?: Record<string, string[]> }
    const messages = Object.values(problem.errors ?? {}).flat()
    throw new ApiError(400, messages.join(' ') || 'The upload was rejected.')
  }
  if (!res.ok) throw new ApiError(res.status, `${res.status} ${res.statusText} on /api/replays/check`)
  return res.json() as Promise<ReplayCheck>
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
  checkReplay,
}
