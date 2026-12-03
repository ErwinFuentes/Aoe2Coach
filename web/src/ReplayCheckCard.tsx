import { useState } from 'react'
import { api, describeError, type ReplayCheck } from './api'

/** Upload one .aoe2record and show whether the coach can analyse it (US-16). Nothing is stored yet. */
export function ReplayCheckCard() {
  const [busy, setBusy] = useState(false)
  const [result, setResult] = useState<ReplayCheck>()
  const [error, setError] = useState<string>()

  async function onFile(file: File | undefined) {
    if (!file) return
    setBusy(true)
    setResult(undefined)
    setError(undefined)
    try {
      setResult(await api.checkReplay(file))
    } catch (e) {
      setError(describeError(e))
    } finally {
      setBusy(false)
    }
  }

  return (
    <section className="card">
      <h2>Check a replay</h2>
      <p className="muted">
        Pick a 1v1 <code>.aoe2record</code> from your savegame folder. The coach checks the game version and the players.
      </p>
      <label className="upload">
        <input
          type="file"
          accept=".aoe2record"
          disabled={busy}
          // Reset the value so picking the same file again triggers onChange.
          onChange={e => { void onFile(e.target.files?.[0]); e.target.value = '' }}
        />
      </label>
      {busy && <p className="muted">Reading the replay…</p>}
      {error && <div className="error" role="alert">⚠ {error}</div>}
      {result && <ReplayCheckResult check={result} />}
    </section>
  )
}

function ReplayCheckResult({ check }: { check: ReplayCheck }) {
  const version = check.saveVersion != null ? `build ${check.gameBuild ?? '?'} · save ${check.saveVersion}` : 'unknown version'
  return (
    <div className="replay-result">
      {check.accepted
        ? <p className="ok">✓ Ready for coaching{check.vsAi ? ' · opponent is the AI' : ''}</p>
        : check.problems.map(p => <div key={p} className="error" role="alert">⚠ {p}</div>)}
      <p className="muted">
        {[check.map, check.durationMinutes != null ? `${check.durationMinutes} min` : null, version].filter(Boolean).join(' · ')}
      </p>
      {check.players.length > 0 && (
        <div className="table-wrap">
          <table>
            <thead>
              <tr><th>#</th><th>Player</th><th>Civilization</th><th>Result</th></tr>
            </thead>
            <tbody>
              {check.players.map(p => (
                <tr key={p.number}>
                  <td>{p.number}</td>
                  <td>{p.name}{p.isAi && <span className="muted"> · AI</span>}</td>
                  <td>{p.civilization}</td>
                  <td>{p.won == null ? <span className="muted">unknown</span> : p.won ? 'Won' : 'Lost'}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
    </div>
  )
}
