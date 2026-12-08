import { useCallback, useEffect, useState } from 'react'
import {
  api, describeError, type MetricAverage, type MyAverages, type PlayerMetrics, type Replay, type ReplayImport, type ReplayPlayer,
} from './api'

/** One line per uploaded file: what the API answered, or why the upload failed. */
type UploadResult = { fileName: string; import?: ReplayImport; error?: string }

/** Upload replays (US-02) and list your games plus the rejected uploads (US-03). */
export function MyGames() {
  const [replays, setReplays] = useState<Replay[]>([])
  const [averages, setAverages] = useState<MyAverages>()
  const [recalculating, setRecalculating] = useState(false)
  const [recalcNote, setRecalcNote] = useState<string>()
  const [listError, setListError] = useState<string>()
  const [busy, setBusy] = useState(false)
  const [results, setResults] = useState<UploadResult[]>([])

  const load = useCallback((signal?: AbortSignal) =>
    // Each call sets its own state, so a failing averages call doesn't hide the games list.
    Promise.all([api.replays(50, signal).then(setReplays), api.myAverages(signal).then(setAverages)])
      .then(() => setListError(undefined))
      .catch(e => { if (!signal?.aborted) setListError(describeError(e)) }), [])

  async function recalculate() {
    setRecalculating(true)
    try {
      const r = await api.recalculateMetrics()
      // Say why some games still have no metrics, or the button looks like it does nothing.
      const skipped = [
        r.missingFile > 0 ? `${r.missingFile} raw file${r.missingFile === 1 ? ' is' : 's are'} missing` : null,
        r.unreadable > 0 ? `${r.unreadable} file${r.unreadable === 1 ? '' : 's'} could not be read` : null,
      ].filter(Boolean)
      setRecalcNote(`${r.updated} updated${skipped.length ? `; ${skipped.join(', ')}` : ''}.`)
      await load()
    } catch (e) {
      setListError(describeError(e))
    } finally {
      setRecalculating(false)
    }
  }

  useEffect(() => {
    const controller = new AbortController()
    void load(controller.signal)
    return () => controller.abort()
  }, [load])

  async function onFiles(files: File[]) {
    if (files.length === 0) return
    setBusy(true)
    setResults([])
    // One at a time: each upload starts a Python process on the API side.
    for (const file of files) {
      let result: UploadResult
      try {
        result = { fileName: file.name, import: await api.importReplay(file) }
      } catch (e) {
        result = { fileName: file.name, error: describeError(e) }
      }
      setResults(prev => [...prev, result])
    }
    setBusy(false)
    await load()
  }

  const games = replays.filter(r => r.status === 'Imported')
  const rejected = replays.filter(r => r.status === 'Rejected')
  const me = averages?.profileId
  // Games imported before phase 3 (or before a rule changed) have no metrics until they are recalculated.
  const missingMetrics = games.some(g => g.players.some(p => p.profileId === me && !p.metrics))

  return (
    <>
      <section className="card">
        <h2>Upload replays</h2>
        <p className="muted">
          Pick one or more 1v1 <code>.aoe2record</code> files from your savegame folder. Accepted games are stored;
          the same file is never imported twice.
        </p>
        <label className="upload">
          <input
            type="file"
            accept=".aoe2record"
            multiple
            disabled={busy}
            // Reset the value so picking the same files again triggers onChange.
            onChange={e => { void onFiles([...(e.target.files ?? [])]); e.target.value = '' }}
          />
        </label>
        {busy && <p className="muted">Reading the replays…</p>}
        {results.length > 0 && (
          <div className="replay-result">
            {results.map((r, i) => <UploadLine key={`${i}-${r.fileName}`} result={r} />)}
          </div>
        )}
      </section>

      <section className="card">
        <h2>My games</h2>
        {listError && <div className="error" role="alert">⚠ {listError}</div>}
        {averages && averages.games > 0 && <AveragesLine averages={averages} />}
        {missingMetrics && (
          <p className="muted">
            Some games have no metrics yet.{' '}
            <button type="button" onClick={() => void recalculate()} disabled={recalculating}>
              {recalculating ? 'Reading the replays…' : 'Calculate them'}
            </button>
          </p>
        )}
        {recalcNote && <p className="muted">Metrics: {recalcNote}</p>}
        {games.length > 0
          ? <GamesTable games={games} me={me} averages={averages} />
          : !listError && <p className="muted">No games yet. Upload a replay above.</p>}
        {rejected.length > 0 && (
          <details className="import-log">
            <summary className="muted">Rejected uploads ({rejected.length})</summary>
            <ul>
              {rejected.map(r => (
                <li key={r.id}>
                  <code>{r.fileName}</code> <span className="muted">· {formatDate(r.uploadedAtUtc)}</span>
                  <br />{r.problems.join(' ')}
                </li>
              ))}
            </ul>
          </details>
        )}
      </section>
    </>
  )
}

function UploadLine({ result }: { result: UploadResult }) {
  if (result.error) return <div className="error" role="alert">⚠ {result.fileName}: {result.error}</div>
  const { outcome, replay } = result.import!
  switch (outcome) {
    case 'Imported':
      return <p className="ok">✓ Imported: {describeGame(replay)}</p>
    case 'AlreadyImported':
      return <p className="muted">Already imported on {formatDate(replay.uploadedAtUtc)}: {describeGame(replay)}</p>
    default:
      return <div className="error" role="alert">⚠ {result.fileName}: {replay.problems.join(' ')}</div>
  }
}

function AveragesLine({ averages: a }: { averages: MyAverages }) {
  const item = (label: string, avg: MetricAverage, format: (v: number) => string) =>
    avg.value == null ? null : (
      <span key={label}>
        {label} <strong>{format(avg.value)}</strong>
        {avg.games < a.games && <span className="muted"> ({avg.games})</span>}
      </span>
    )
  const items = [
    item('Loom', a.loomSeconds, clock),
    item('Feudal', a.feudalSeconds, clock),
    item('Castle', a.castleSeconds, clock),
    item('Imperial', a.imperialSeconds, clock),
    item('eAPM', a.eapm, v => Math.round(v).toString()),
  ].filter(Boolean)
  return (
    <p className="averages">
      Your averages over {a.games} {a.games === 1 ? 'game' : 'games'}: {items.flatMap((x, i) => (i ? [' · ', x] : [x]))}
    </p>
  )
}

/** Which way is "better" for a metric, and how big a difference is worth a colour. */
type MetricColumn = {
  label: string
  value: (m: PlayerMetrics) => number | null
  click?: (m: PlayerMetrics) => number | null
  average: (a: MyAverages) => MetricAverage
  format: (v: number) => string
  lowerIsBetter: boolean
  threshold: number
}

const metricColumns: MetricColumn[] = [
  { label: 'Loom', value: m => m.loomSeconds, average: a => a.loomSeconds, format: clock, lowerIsBetter: true, threshold: 30 },
  { label: 'Feudal', value: m => m.feudalSeconds, click: m => m.feudalClickSeconds, average: a => a.feudalSeconds, format: clock, lowerIsBetter: true, threshold: 30 },
  { label: 'Castle', value: m => m.castleSeconds, click: m => m.castleClickSeconds, average: a => a.castleSeconds, format: clock, lowerIsBetter: true, threshold: 30 },
  { label: 'Imperial', value: m => m.imperialSeconds, click: m => m.imperialClickSeconds, average: a => a.imperialSeconds, format: clock, lowerIsBetter: true, threshold: 30 },
  { label: 'eAPM', value: m => m.eapm, average: a => a.eapm, format: v => v.toString(), lowerIsBetter: false, threshold: 5 },
]

function GamesTable({ games, me, averages }: { games: Replay[]; me?: number; averages?: MyAverages }) {
  return (
    <div className="table-wrap">
      <table>
        <thead>
          <tr>
            <th>Played</th><th>Map</th><th>Players</th><th>Winner</th><th>Duration</th><th>Type</th>
            {metricColumns.map(c => <th key={c.label} className="num" title="Your time in this game">{c.label}</th>)}
          </tr>
        </thead>
        <tbody>
          {games.map(g => {
            const mine = g.players.find(p => p.profileId === me)?.metrics
            return (
              <tr key={g.id}>
                <td>{g.playedAtUtc ? formatDate(g.playedAtUtc) : '—'}</td>
                <td>{g.map ?? '—'}</td>
                <td>{g.players.map(playerLabel).join(' vs ')}</td>
                <td>{winner(g.players) ?? <span className="muted">unknown</span>}</td>
                <td>{g.durationMinutes != null ? `${g.durationMinutes} min` : '—'}</td>
                <td>{g.vsAi ? 'vs AI' : g.rated ? 'Ranked' : 'Unranked'}</td>
                {metricColumns.map(c => <MetricCell key={c.label} column={c} metrics={mine} averages={averages} />)}
              </tr>
            )
          })}
        </tbody>
      </table>
    </div>
  )
}

function MetricCell({ column: c, metrics, averages }: { column: MetricColumn; metrics?: PlayerMetrics | null; averages?: MyAverages }) {
  const value = metrics ? c.value(metrics) : null
  if (value == null) {
    // Clicked but the game ended first: say so instead of a bare dash.
    const click = metrics && c.click?.(metrics)
    return <td className="num muted" title={click != null ? `Clicked at ${clock(click)}; the game ended first` : undefined}>—</td>
  }
  const average = averages ? c.average(averages).value : null
  const diff = average == null ? 0 : (value - average) * (c.lowerIsBetter ? -1 : 1)
  const tone = diff >= c.threshold ? 'better' : diff <= -c.threshold ? 'worse' : undefined
  const click = metrics && c.click?.(metrics)
  const title = [
    click != null ? `clicked at ${clock(click)}` : null,
    average != null ? `your average ${c.format(average)}` : null,
  ].filter(Boolean).join(' · ')
  return <td className={`num ${tone ?? ''}`} title={title || undefined}>{c.format(value)}</td>
}

/** Game time as m:ss (or h:mm:ss for very long games). */
function clock(seconds: number) {
  const s = Math.round(seconds)
  const h = Math.floor(s / 3600)
  const mm = Math.floor((s % 3600) / 60)
  const ss = String(s % 60).padStart(2, '0')
  return h > 0 ? `${h}:${String(mm).padStart(2, '0')}:${ss}` : `${mm}:${ss}`
}

const playerLabel = (p: ReplayPlayer) => `${p.name}${p.isAi ? ' (AI)' : ''} · ${p.civilization}`

const winner = (players: ReplayPlayer[]) => players.find(p => p.won)?.name

function describeGame(r: Replay) {
  return [r.map, r.players.map(playerLabel).join(' vs '), winner(r.players) && `${winner(r.players)} won`]
    .filter(Boolean)
    .join(' · ')
}

// The API sends UTC ("…Z"); the browser shows it in your own time zone.
const formatDate = (iso: string) =>
  new Date(iso).toLocaleString(undefined, { dateStyle: 'medium', timeStyle: 'short' })
