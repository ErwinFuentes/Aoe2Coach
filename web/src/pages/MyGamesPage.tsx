import { useCallback, useEffect, useState } from 'react'
import { api, describeError, type MetricAverage, type MyAverages, type PlayerMetrics, type Replay, type ReplayImport } from '../api'
import { Tile } from '../components/Tile'
import { clock, describeGame, duration, formatDate, gameType, playerLabel, sides } from '../format'
import { navigate, paths, usePageTitle } from '../router'

/** One line per uploaded file: what the API answered, or why the upload failed. */
type UploadResult = { fileName: string; import?: ReplayImport; error?: string }

/** The start page: your averages, upload (US-02), your games and the rejected uploads (US-03). */
export function MyGamesPage() {
  usePageTitle('My games')
  const [replays, setReplays] = useState<Replay[]>([])
  const [averages, setAverages] = useState<MyAverages>()
  const [loading, setLoading] = useState(true)
  const [listError, setListError] = useState<string>()
  const [busy, setBusy] = useState(false)
  const [results, setResults] = useState<UploadResult[]>([])
  const [recalculating, setRecalculating] = useState(false)
  const [recalcNote, setRecalcNote] = useState<string>()

  const load = useCallback((signal?: AbortSignal) =>
    // Each call sets its own state, so a failing averages call doesn't hide the games list.
    Promise.all([api.replays(50, signal).then(setReplays), api.myAverages(signal).then(setAverages)])
      .then(() => setListError(undefined))
      .catch(e => { if (!signal?.aborted) setListError(describeError(e)) })
      .finally(() => { if (!signal?.aborted) setLoading(false) }), [])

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
      if (!file.name.toLowerCase().endsWith('.aoe2record')) {
        result = { fileName: file.name, error: 'Not a .aoe2record replay, skipped.' }
      } else {
        try {
          result = { fileName: file.name, import: await api.importReplay(file) }
        } catch (e) {
          result = { fileName: file.name, error: describeError(e) }
        }
      }
      setResults(prev => [...prev, result])
    }
    setBusy(false)
    await load()
  }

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

  const games = replays.filter(r => r.status === 'Imported')
  const rejected = replays.filter(r => r.status === 'Rejected')
  const me = averages?.profileId
  // Games imported before phase 3 (or before a rule changed) have no metrics until they are recalculated.
  const missingMetrics = games.some(g => g.players.some(p => p.profileId === me && !p.metrics))

  return (
    <>
      <header className="page-head">
        <h1>My games</h1>
        <p className="muted">Your 1v1 replays. Click a game to see what happened in it.</p>
      </header>

      {averages && averages.games > 0 && <AverageTiles averages={averages} />}

      <section className="card">
        <DropZone busy={busy} onFiles={files => void onFiles(files)} />
        {results.length > 0 && (
          <div className="replay-result">
            {results.map((r, i) => <UploadLine key={`${i}-${r.fileName}`} result={r} />)}
          </div>
        )}
      </section>

      <section className="card">
        <div className="card-head">
          <h2>Games</h2>
          <span className="muted">Blue = 30 s better than your average · red = 30 s worse (5 for eAPM)</span>
        </div>
        {listError && <div className="error" role="alert">⚠ {listError}</div>}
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
          : !listError && <p className="muted">{loading ? 'Loading…' : 'No games yet. Drop a replay above.'}</p>}
      </section>

      {rejected.length > 0 && (
        <details className="import-log">
          <summary>
            {rejected.length} {rejected.length === 1 ? 'upload was' : 'uploads were'} not imported
          </summary>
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
    </>
  )
}

function AverageTiles({ averages: a }: { averages: MyAverages }) {
  const note = (avg: MetricAverage) =>
    avg.games === 0 ? 'not in any game yet' : `average of ${avg.games} ${avg.games === 1 ? 'game' : 'games'}`
  const time = (avg: MetricAverage) => (avg.value == null ? '—' : clock(avg.value))
  const idle = (avg: MetricAverage) => (avg.value == null ? '—' : duration(avg.value))
  return (
    <section className="tiles" aria-label="Your averages">
      <Tile label="Feudal reached" value={time(a.feudalSeconds)} note={note(a.feudalSeconds)} />
      <Tile label="Castle reached" value={time(a.castleSeconds)} note={note(a.castleSeconds)} />
      <Tile label="Loom" value={time(a.loomSeconds)} note={note(a.loomSeconds)} />
      <Tile label="TC idle · Dark Age" value={idle(a.tcIdleDarkSeconds)} note={`at least · ${note(a.tcIdleDarkSeconds)}`} />
      <Tile label="TC idle · Feudal" value={idle(a.tcIdleFeudalSeconds)} note={`at least · ${note(a.tcIdleFeudalSeconds)}`} />
      <Tile label="eAPM" value={a.eapm.value == null ? '—' : Math.round(a.eapm.value)} note={note(a.eapm)} />
    </section>
  )
}

/** A file picker that also takes files dropped on it. */
function DropZone({ busy, onFiles }: { busy: boolean; onFiles: (files: File[]) => void }) {
  const [over, setOver] = useState(false)
  return (
    <label
      className={`dropzone${over ? ' over' : ''}${busy ? ' busy' : ''}`}
      // preventDefault on dragover is what allows a drop; without it the browser opens the file instead.
      onDragOver={e => { e.preventDefault(); setOver(true) }}
      // dragleave also fires when moving onto the icon or text inside; only leaving the zone itself counts.
      onDragLeave={e => { if (!e.currentTarget.contains(e.relatedTarget as Node | null)) setOver(false) }}
      onDrop={e => { e.preventDefault(); setOver(false); if (!busy) onFiles([...e.dataTransfer.files]) }}
    >
      <svg aria-hidden="true" width="28" height="28" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.8" strokeLinecap="round" strokeLinejoin="round">
        <path d="M12 16V4" /><path d="m7 9 5-5 5 5" /><path d="M4 16v3a1 1 0 0 0 1 1h14a1 1 0 0 0 1-1v-3" />
      </svg>
      <strong>{busy ? 'Reading the replays…' : 'Drop .aoe2record files here, or choose files'}</strong>
      <span className="muted">1v1 games from your savegame folder · the same file is never imported twice</span>
      <input
        type="file"
        accept=".aoe2record"
        multiple
        disabled={busy}
        className="visually-hidden"
        // Reset the value so picking the same files again triggers onChange.
        onChange={e => { onFiles([...(e.target.files ?? [])]); e.target.value = '' }}
      />
    </label>
  )
}

function UploadLine({ result }: { result: UploadResult }) {
  if (result.error) return <div className="error" role="alert">⚠ {result.fileName}: {result.error}</div>
  const { outcome, replay } = result.import!
  const game = <a href={paths.game(replay.id)}>{replay.players.map(playerLabel).join(' vs ')} · {describeGame(replay)}</a>
  switch (outcome) {
    case 'Imported':
      return <p className="ok">✓ Imported: {game}</p>
    case 'AlreadyImported':
      return <p className="muted">Already imported on {formatDate(replay.uploadedAtUtc)}: {game}</p>
    default:
      return <div className="error" role="alert">⚠ {result.fileName}: {replay.problems.join(' ')}</div>
  }
}

/** Which way is "better" for a metric, and how big a difference is worth a colour. */
type MetricColumn = {
  label: string
  /** Tooltip of the column header. */
  title: string
  value: (m: PlayerMetrics) => number | null
  click?: (m: PlayerMetrics) => number | null
  average: (a: MyAverages) => MetricAverage
  format: (v: number) => string
  lowerIsBetter: boolean
  threshold: number
}

const metricColumns: MetricColumn[] = [
  { label: 'Feudal', title: 'When you reached Feudal Age', value: m => m.feudalSeconds, click: m => m.feudalClickSeconds, average: a => a.feudalSeconds, format: clock, lowerIsBetter: true, threshold: 30 },
  { label: 'Castle', title: 'When you reached Castle Age', value: m => m.castleSeconds, click: m => m.castleClickSeconds, average: a => a.castleSeconds, format: clock, lowerIsBetter: true, threshold: 30 },
  { label: 'Idle Dark', title: 'Town Center idle in the Dark Age (at least)', value: m => m.tcIdleDarkSeconds, average: a => a.tcIdleDarkSeconds, format: duration, lowerIsBetter: true, threshold: 15 },
  { label: 'Idle Feudal', title: 'Town Center idle in the Feudal Age (at least)', value: m => m.tcIdleFeudalSeconds, average: a => a.tcIdleFeudalSeconds, format: duration, lowerIsBetter: true, threshold: 15 },
  { label: 'eAPM', title: 'Effective actions per minute', value: m => m.eapm, average: a => a.eapm, format: v => Math.round(v).toString(), lowerIsBetter: false, threshold: 5 },
]

function GamesTable({ games, me, averages }: { games: Replay[]; me?: number; averages?: MyAverages }) {
  return (
    <div className="table-wrap">
      <table>
        <thead>
          <tr>
            <th>Played</th><th>Result</th><th>Opponent</th><th>Map</th>
            {metricColumns.map(c => <th key={c.label} className="num" title={c.title}>{c.label}</th>)}
            <th><span className="visually-hidden">Open</span></th>
          </tr>
        </thead>
        <tbody>
          {games.map(g => {
            const { me: mine, opponent } = sides(g, me)
            return (
              // The whole row opens the game; the link in the last cell is the same thing for the keyboard.
              <tr key={g.id} className="clickable" onClick={() => navigate(paths.game(g.id))}>
                <td>{g.playedAtUtc ? formatDate(g.playedAtUtc) : '—'}</td>
                <td><Result won={mine?.won} /></td>
                <td>
                  {opponent
                    ? <>{opponent.name}{opponent.isAi && ' (AI)'} <span className="muted">· {opponent.civilization}</span></>
                    : g.players.map(p => p.name).join(' vs ')}
                </td>
                <td>{g.map ?? '—'} <span className="muted">· {gameType(g)}</span></td>
                {metricColumns.map(c => <MetricCell key={c.label} column={c} metrics={mine?.metrics} averages={averages} />)}
                <td className="num"><a href={paths.game(g.id)} onClick={e => e.stopPropagation()}>Open →</a></td>
              </tr>
            )
          })}
        </tbody>
      </table>
    </div>
  )
}

function Result({ won }: { won: boolean | null | undefined }) {
  if (won == null) return <span className="muted">—</span>
  return won ? <span className="result win">Win</span> : <span className="result loss">Loss</span>
}

function MetricCell({ column: c, metrics, averages }: { column: MetricColumn; metrics?: PlayerMetrics | null; averages?: MyAverages }) {
  const value = metrics ? c.value(metrics) : null
  const click = metrics ? c.click?.(metrics) : null
  if (value == null) {
    // Clicked but the game ended first: say so instead of a bare dash.
    return <td className="num muted" title={click != null ? `Clicked at ${clock(click)}; the game ended first` : undefined}>—</td>
  }
  const average = averages ? c.average(averages).value : null
  const diff = average == null ? 0 : (value - average) * (c.lowerIsBetter ? -1 : 1)
  const tone = diff >= c.threshold ? 'better' : diff <= -c.threshold ? 'worse' : ''
  const title = [
    click != null ? `clicked at ${clock(click)}` : null,
    average != null ? `your average ${c.format(average)}` : null,
  ].filter(Boolean).join(' · ')
  return <td className={`num ${tone}`} title={title || undefined}>{c.format(value)}</td>
}
