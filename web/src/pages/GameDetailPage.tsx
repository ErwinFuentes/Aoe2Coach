import { useEffect, useState } from 'react'
import { api, ApiError, describeError, type MetricAverage, type MyAverages, type PlayerMetrics, type Replay, type ReplayPlayer } from '../api'
import { AgeTimeline } from '../components/AgeTimeline'
import { clock, duration, formatDate, gameType, sides, winner } from '../format'
import { paths, usePageTitle } from '../router'

/** One game (#/games/12): the age-up timeline and you vs your opponent. Phase 3 adds villagers and build order. */
export function GameDetailPage({ id }: { id: number }) {
  const [replay, setReplay] = useState<Replay>()
  const [averages, setAverages] = useState<MyAverages>()
  const [notFound, setNotFound] = useState(false)
  const [error, setError] = useState<string>()

  useEffect(() => {
    const controller = new AbortController()
    api.replay(id, controller.signal)
      .then(setReplay)
      .catch(e => {
        if (controller.signal.aborted) return
        if (e instanceof ApiError && e.status === 404) setNotFound(true)
        else setError(describeError(e))
      })
    // Without the averages the page still works: "you" and the "vs your average" column are just missing.
    api.myAverages(controller.signal)
      .then(setAverages)
      .catch(e => { if (!controller.signal.aborted) setError(describeError(e)) })
    return () => controller.abort()
  }, [id])

  const { me, opponent } = replay ? sides(replay, averages?.profileId) : { me: undefined, opponent: undefined }
  // You first, when this is your game.
  const players = replay ? (me && opponent ? [me, opponent] : replay.players) : []
  const title = players.length > 0 ? players.map(p => p.name).join(' vs ') : `Game ${id}`
  usePageTitle(title)

  return (
    <>
      <a className="back" href={paths.games}>← My games</a>
      {error && <div className="error" role="alert">⚠ {error}</div>}
      {notFound && (
        <section className="card">
          <h1>Game not found</h1>
          <p className="muted">There is no game number {id}. It may have been removed, or the link is wrong.</p>
        </section>
      )}
      {!replay && !notFound && !error && <p className="muted">Loading…</p>}

      {replay?.status === 'Rejected' && (
        <section className="card">
          <h1>{replay.fileName}</h1>
          <p className="muted">This upload was not imported: {replay.problems.join(' ')}</p>
        </section>
      )}

      {replay?.status === 'Imported' && (
        <>
          <header className="page-head with-chip">
            <div>
              <h1>{title}</h1>
              <p className="muted">
                {[replay.map, gameType(replay), replay.durationMinutes != null && `${replay.durationMinutes} min`,
                  replay.playedAtUtc && formatDate(replay.playedAtUtc)].filter(Boolean).join(' · ')}
              </p>
            </div>
            <ResultChip me={me} replay={replay} />
          </header>

          <section className="card">
            <h2>Age-up timeline</h2>
            <AgeTimeline
              rows={players.map(p => ({ name: p.name, you: p === me, metrics: p.metrics }))}
              durationSeconds={(replay.durationMinutes ?? 0) * 60}
            />
            {me && opponent && <Takeaways me={me} opponent={opponent} />}
          </section>

          <section className="card">
            <h2>Side by side</h2>
            <ComparisonTable players={players} me={me} averages={me ? averages : undefined} />
            <p className="muted small">
              TC idle = the gaps in your first Town Center's queue. It's a minimum: a villager click without 50 food is
              still in the replay, as if the Town Center got to work. Click villagers only when you can pay, and this
              number becomes exact.
            </p>
          </section>

          <section className="next-grid" aria-label="Coming in phase 3">
            <NextCard tag="Next · US-07" title="Build order" text="The buildings and techs you started, in order, with times." />
            <NextCard tag="Later · US-08" title="Villagers over time" text="Your villager count each minute against your opponent's." />
          </section>
        </>
      )}
    </>
  )
}

function ResultChip({ me, replay }: { me?: ReplayPlayer; replay: Replay }) {
  if (me) {
    if (me.won == null) return <span className="chip">Result unknown</span>
    return me.won ? <span className="chip win">You won</span> : <span className="chip loss">You lost</span>
  }
  const name = winner(replay.players)
  return name ? <span className="chip">{name} won</span> : null
}

const ageNames = [
  { label: 'Feudal', reached: (m: PlayerMetrics) => m.feudalSeconds },
  { label: 'Castle', reached: (m: PlayerMetrics) => m.castleSeconds },
  { label: 'Imperial', reached: (m: PlayerMetrics) => m.imperialSeconds },
]

/** One sentence per age: who got there first, and by how much. */
function Takeaways({ me, opponent }: { me: ReplayPlayer; opponent: ReplayPlayer }) {
  if (!me.metrics || !opponent.metrics) return null
  const ageLines = ageNames.flatMap(({ label, reached }) => {
    const mine = reached(me.metrics!)
    const theirs = reached(opponent.metrics!)
    if (mine != null && theirs != null) {
      const diff = mine - theirs
      if (Math.abs(diff) < 5) return [`You reached ${label} at the same time as ${opponent.name}.`]
      return [`You reached ${label} ${duration(diff)} ${diff < 0 ? 'before' : 'after'} ${opponent.name}.`]
    }
    if (mine != null) return [`You reached ${label}; ${opponent.name} never did.`]
    if (theirs != null) return [`${opponent.name} reached ${label} at ${clock(theirs)}; you never did.`]
    return []
  })
  const lines = [...ageLines, ...idleLine(me.metrics)]
  if (lines.length === 0) return null
  return <ul className="takeaways">{lines.map(l => <li key={l}>{l}</li>)}</ul>
}

/** "Your Town Center stood idle at least 46 s in the Dark Age and 1:07 in Feudal." Nothing when it never stood still. */
function idleLine(m: PlayerMetrics): string[] {
  const parts = [
    m.tcIdleDarkSeconds ? `${duration(m.tcIdleDarkSeconds)} in the Dark Age` : null,
    m.tcIdleFeudalSeconds ? `${duration(m.tcIdleFeudalSeconds)} in Feudal` : null,
  ].filter(Boolean)
  return parts.length === 0 ? [] : [`Your Town Center stood idle at least ${parts.join(' and ')}.`]
}

type Row = {
  label: string
  /** Text for one player's cell. */
  cell: (p: ReplayPlayer) => string
  /** Your value and average, for the "vs your average" columns. */
  compare?: { value: (m: PlayerMetrics) => number | null; average: (a: MyAverages) => MetricAverage; kind: Kind }
}

/** time = a moment (earlier is better), idle = seconds wasted (less is better), count = more is better. */
type Kind = 'time' | 'idle' | 'count'

const thresholds: Record<Kind, number> = { time: 30, idle: 15, count: 5 }

const idleCell = (idle: (m: PlayerMetrics) => number | null) =>
  (p: ReplayPlayer) => {
    const v = p.metrics ? idle(p.metrics) : null
    if (v != null) return `at least ${duration(v)}`
    return p.isAi ? 'not recorded (AI)' : '—'
  }

const ageCell = (click: (m: PlayerMetrics) => number | null, reached: (m: PlayerMetrics) => number | null) =>
  (p: ReplayPlayer) => {
    const m = p.metrics
    const c = m ? click(m) : null
    const r = m ? reached(m) : null
    if (c != null && r != null) return `${clock(c)} → ${clock(r)}`
    if (r != null) return clock(r)
    if (c != null) return `clicked ${clock(c)}, not reached`
    return '—'
  }

const rows: Row[] = [
  { label: 'Civilization', cell: p => p.civilization },
  {
    label: 'Loom', cell: p => (p.metrics?.loomSeconds != null ? clock(p.metrics.loomSeconds) : '—'),
    compare: { value: m => m.loomSeconds, average: a => a.loomSeconds, kind: 'time' },
  },
  {
    label: 'Feudal (click → reached)', cell: ageCell(m => m.feudalClickSeconds, m => m.feudalSeconds),
    compare: { value: m => m.feudalSeconds, average: a => a.feudalSeconds, kind: 'time' },
  },
  {
    label: 'Castle (click → reached)', cell: ageCell(m => m.castleClickSeconds, m => m.castleSeconds),
    compare: { value: m => m.castleSeconds, average: a => a.castleSeconds, kind: 'time' },
  },
  {
    label: 'Imperial (click → reached)', cell: ageCell(m => m.imperialClickSeconds, m => m.imperialSeconds),
    compare: { value: m => m.imperialSeconds, average: a => a.imperialSeconds, kind: 'time' },
  },
  {
    label: 'TC idle, Dark Age', cell: idleCell(m => m.tcIdleDarkSeconds),
    compare: { value: m => m.tcIdleDarkSeconds, average: a => a.tcIdleDarkSeconds, kind: 'idle' },
  },
  {
    label: 'TC idle, Feudal Age', cell: idleCell(m => m.tcIdleFeudalSeconds),
    compare: { value: m => m.tcIdleFeudalSeconds, average: a => a.tcIdleFeudalSeconds, kind: 'idle' },
  },
  {
    label: 'eAPM', cell: p => (p.metrics?.eapm != null ? String(p.metrics.eapm) : p.isAi ? 'not recorded (AI)' : '—'),
    compare: { value: m => m.eapm, average: a => a.eapm, kind: 'count' },
  },
]

function ComparisonTable({ players, me, averages }: { players: ReplayPlayer[]; me?: ReplayPlayer; averages?: MyAverages }) {
  // Nobody got near Imperial in most games: hide the row instead of showing a line of dashes.
  const visible = rows.filter(r => !r.label.startsWith('Imperial') || players.some(p => r.cell(p) !== '—'))
  return (
    <div className="table-wrap">
      <table>
        <thead>
          <tr>
            <th>Metric</th>
            {players.map(p => <th key={p.number} className="num">{p.name}{p === me && ' (you)'}</th>)}
            {averages && <><th className="num">Your average</th><th className="num">vs your average</th></>}
          </tr>
        </thead>
        <tbody>
          {visible.map(r => (
            <tr key={r.label}>
              <th scope="row" className="row-head">{r.label}</th>
              {players.map(p => <td key={p.number} className="num">{r.cell(p)}</td>)}
              {averages && <VsAverage row={r} me={me!} averages={averages} />}
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  )
}

/** Your average for the row and how this game compares: blue = better, red = worse (30 s, 15 s idle, or 5 eAPM). */
function VsAverage({ row, me, averages }: { row: Row; me: ReplayPlayer; averages: MyAverages }) {
  const c = row.compare
  const average = c ? c.average(averages).value : null
  const value = c && me.metrics ? c.value(me.metrics) : null
  if (!c || average == null) return <><td className="num muted">—</td><td className="num muted">—</td></>

  const shownAverage = c.kind === 'time' ? clock(average) : c.kind === 'idle' ? duration(average) : String(Math.round(average))
  if (value == null) return <><td className="num">{shownAverage}</td><td className="num muted">—</td></>

  const diff = value - average
  const better = c.kind === 'count' ? diff : -diff
  const threshold = thresholds[c.kind]
  const tone = better >= threshold ? 'better' : better <= -threshold ? 'worse' : ''
  const text =
    c.kind === 'count' ? (Math.round(diff) === 0 ? 'same' : `${diff > 0 ? '+' : '−'}${Math.round(Math.abs(diff))}`)
    : Math.abs(diff) < 1 ? 'same'
    : c.kind === 'time' ? `${duration(diff)} ${diff < 0 ? 'faster' : 'slower'}`
    : `${duration(diff)} ${diff < 0 ? 'less' : 'more'}`
  return <><td className="num">{shownAverage}</td><td className={`num ${tone}`}>{text}</td></>
}

function NextCard({ tag, title, text }: { tag: string; title: string; text: string }) {
  return (
    <div className="next-card">
      <div className="next-tag">{tag}</div>
      <div className="next-title">{title}</div>
      <p className="muted">{text}</p>
    </div>
  )
}
