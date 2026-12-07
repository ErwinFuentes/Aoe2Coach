import { useCallback, useEffect, useState } from 'react'
import { api, describeError, type Replay, type ReplayImport, type ReplayPlayer } from './api'

/** One line per uploaded file: what the API answered, or why the upload failed. */
type UploadResult = { fileName: string; import?: ReplayImport; error?: string }

/** Upload replays (US-02) and list your games plus the rejected uploads (US-03). */
export function MyGames() {
  const [replays, setReplays] = useState<Replay[]>([])
  const [listError, setListError] = useState<string>()
  const [busy, setBusy] = useState(false)
  const [results, setResults] = useState<UploadResult[]>([])

  const load = useCallback((signal?: AbortSignal) =>
    api.replays(50, signal)
      .then(r => { setReplays(r); setListError(undefined) })
      .catch(e => { if (!signal?.aborted) setListError(describeError(e)) }), [])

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
        {games.length > 0
          ? <GamesTable games={games} />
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

function GamesTable({ games }: { games: Replay[] }) {
  return (
    <div className="table-wrap">
      <table>
        <thead>
          <tr><th>Played</th><th>Map</th><th>Players</th><th>Winner</th><th>Duration</th><th>Type</th></tr>
        </thead>
        <tbody>
          {games.map(g => (
            <tr key={g.id}>
              <td>{g.playedAtUtc ? formatDate(g.playedAtUtc) : '—'}</td>
              <td>{g.map ?? '—'}</td>
              <td>{g.players.map(playerLabel).join(' vs ')}</td>
              <td>{winner(g.players) ?? <span className="muted">unknown</span>}</td>
              <td>{g.durationMinutes != null ? `${g.durationMinutes} min` : '—'}</td>
              <td>{g.vsAi ? 'vs AI' : g.rated ? 'Ranked' : 'Unranked'}</td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  )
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
