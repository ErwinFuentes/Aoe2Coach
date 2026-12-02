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
  player: string
  civilization: string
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

async function get<T>(path: string): Promise<T> {
  const res = await fetch(path)
  if (!res.ok) throw new Error(`${res.status} ${res.statusText} on ${path}`)
  return res.json() as Promise<T>
}

function qs(params: Record<string, number | undefined>) {
  const s = new URLSearchParams()
  for (const [k, v] of Object.entries(params)) if (v !== undefined) s.set(k, String(v))
  const str = s.toString()
  return str ? `?${str}` : ''
}

export const api = {
  overview: () => get<Overview>('/api/stats/overview'),
  civWinRates: (mapId?: number, playerId?: number) =>
    get<CivWinRate[]>(`/api/stats/civ-winrates${qs({ mapId, playerId })}`),
  maps: () => get<NamedItem[]>('/api/maps'),
  players: () => get<PlayerSummary[]>('/api/players'),
  matches: (playerId?: number, take = 15) => get<Match[]>(`/api/matches${qs({ playerId, take })}`),
}
