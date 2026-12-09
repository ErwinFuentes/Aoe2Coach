import type { Replay, ReplayPlayer } from './api'

/** Game time as m:ss (or h:mm:ss for very long games). */
export function clock(seconds: number) {
  const s = Math.round(seconds)
  const h = Math.floor(s / 3600)
  const mm = Math.floor((s % 3600) / 60)
  const ss = String(s % 60).padStart(2, '0')
  return h > 0 ? `${h}:${String(mm).padStart(2, '0')}:${ss}` : `${mm}:${ss}`
}

/** A gap in game time, for sentences: "15 s", "2:30". */
export function duration(seconds: number) {
  const s = Math.round(Math.abs(seconds))
  return s < 60 ? `${s} s` : clock(s)
}

// The API sends UTC ("…Z"); the browser shows it in your own time zone.
export const formatDate = (iso: string) =>
  new Date(iso).toLocaleString(undefined, { dateStyle: 'medium', timeStyle: 'short' })

export const playerLabel = (p: ReplayPlayer) => `${p.name}${p.isAi ? ' (AI)' : ''} · ${p.civilization}`

export const winner = (players: ReplayPlayer[]) => players.find(p => p.won)?.name

export const gameType = (r: Replay) => (r.vsAi ? 'vs AI' : r.rated ? 'Ranked' : 'Unranked')

/** "Arabia · Ranked · 26 min" */
export function describeGame(r: Replay) {
  return [r.map, gameType(r), r.durationMinutes != null && `${r.durationMinutes} min`].filter(Boolean).join(' · ')
}

/** You and your opponent in one game. `me` is undefined when the game isn't yours (or "me" isn't known yet). */
export function sides(r: Replay, profileId: number | undefined) {
  const me = profileId == null ? undefined : r.players.find(p => p.profileId === profileId)
  const opponent = me ? r.players.find(p => p !== me) : undefined
  return { me, opponent }
}
