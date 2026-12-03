import { useEffect, useState } from 'react'
import { api, describeError, type CivWinRate, type Match, type NamedItem, type Overview, type PlayerSummary } from './api'
import { CivWinRateChart } from './CivWinRateChart'
import { ReplayCheckCard } from './ReplayCheckCard'

export default function App() {
  const [overview, setOverview] = useState<Overview>()
  const [maps, setMaps] = useState<NamedItem[]>([])
  const [players, setPlayers] = useState<PlayerSummary[]>([])
  const [mapId, setMapId] = useState<number>()
  const [playerId, setPlayerId] = useState<number>()
  const [winRates, setWinRates] = useState<CivWinRate[]>([])
  const [matches, setMatches] = useState<Match[]>([])
  const [showTable, setShowTable] = useState(false)
  // One error per load, so a later success of one never hides a failure of the other.
  const [refError, setRefError] = useState<string>()
  const [error, setError] = useState<string>()

  // Reference data: loaded once.
  useEffect(() => {
    Promise.all([api.overview(), api.maps(), api.players()])
      .then(([o, m, p]) => { setOverview(o); setMaps(m); setPlayers(p) })
      .catch(e => setRefError(describeError(e)))
  }, [])

  // Analytics: reloaded whenever a filter changes.
  useEffect(() => {
    // If the filter changes again before these requests finish, the cleanup below aborts them,
    // so a slow, outdated response can never overwrite the newer one.
    const controller = new AbortController()
    Promise.all([
      api.civWinRates(mapId, playerId, controller.signal),
      api.matches(playerId, 15, controller.signal),
    ])
      .then(([w, m]) => { setWinRates(w); setMatches(m); setError(undefined) })
      .catch(e => { if (!controller.signal.aborted) setError(describeError(e)) })
    return () => controller.abort()
  }, [mapId, playerId])

  const selectedPlayer = players.find(p => p.id === playerId)

  return (
    <main>
      <header>
        <h1>AoE2 Coach</h1>
        <p className="muted">Check your replays · the charts below still use sample data</p>
      </header>

      {[...new Set([refError, error].filter(Boolean))].map(message => (
        <div key={message} className="error" role="alert">⚠ {message}</div>
      ))}

      <ReplayCheckCard />

      {overview && (
        <section className="tiles">
          <Tile label="Matches" value={overview.matches.toLocaleString()} />
          <Tile label="Players" value={overview.players} />
          <Tile label="Civilizations" value={overview.civilizations} />
          <Tile label="Avg. duration" value={`${overview.avgDurationMinutes} min`} />
        </section>
      )}

      <section className="filters">
        <label>
          Map
          <select value={mapId ?? ''} onChange={e => setMapId(e.target.value ? Number(e.target.value) : undefined)}>
            <option value="">All maps</option>
            {maps.map(m => <option key={m.id} value={m.id}>{m.name}</option>)}
          </select>
        </label>
        <label>
          Player
          <select value={playerId ?? ''} onChange={e => setPlayerId(e.target.value ? Number(e.target.value) : undefined)}>
            <option value="">All players</option>
            {players.map(p => <option key={p.id} value={p.id}>{p.name} ({p.currentElo})</option>)}
          </select>
        </label>
      </section>

      <section className="card">
        <div className="card-head">
          <div>
            <h2>Win rate by civilization</h2>
            <p className="muted">
              Difference from a 50% win rate{selectedPlayer ? ` · ${selectedPlayer.name}` : ''}
              {mapId ? ` · ${maps.find(m => m.id === mapId)?.name}` : ''}
            </p>
          </div>
          <button className="link" onClick={() => setShowTable(s => !s)}>
            {showTable ? 'Show chart' : 'Show table'}
          </button>
        </div>
        {showTable ? <WinRateTable rows={winRates} /> : <CivWinRateChart rows={winRates} />}
      </section>

      <section className="card">
        <h2>Latest matches</h2>
        <div className="table-wrap">
          <table>
            <thead>
              <tr><th>Date</th><th>Map</th><th>Winner</th><th>Loser</th><th className="num">Min</th></tr>
            </thead>
            <tbody>
              {matches.map(m => {
                const winner = m.players.find(p => p.won)
                const loser = m.players.find(p => !p.won)
                return (
                  <tr key={m.id}>
                    <td>{new Date(m.playedAtUtc).toLocaleDateString()}</td>
                    <td>{m.map}</td>
                    <td><PlayerCell p={winner} /></td>
                    <td><PlayerCell p={loser} /></td>
                    <td className="num">{m.durationMinutes}</td>
                  </tr>
                )
              })}
            </tbody>
          </table>
        </div>
      </section>
    </main>
  )
}

function Tile({ label, value }: { label: string; value: string | number }) {
  return (
    <div className="tile">
      <div className="tile-label">{label}</div>
      <div className="tile-value">{value}</div>
    </div>
  )
}

function PlayerCell({ p }: { p?: Match['players'][number] }) {
  if (!p) return null
  return <>{p.player} <span className="muted">· {p.civilization} · {p.eloBefore}</span></>
}

function WinRateTable({ rows }: { rows: CivWinRate[] }) {
  return (
    <div className="table-wrap">
      <table>
        <thead>
          <tr><th>Civilization</th><th>Specialty</th><th className="num">Games</th><th className="num">Wins</th><th className="num">Win rate</th></tr>
        </thead>
        <tbody>
          {rows.map(r => (
            <tr key={r.civilizationId} className={r.lowSample ? 'low-sample' : undefined}>
              <td>{r.civilization}{r.lowSample && <span className="muted"> · few games</span>}</td><td>{r.specialty}</td>
              <td className="num">{r.games}</td><td className="num">{r.wins}</td>
              <td className="num">{r.winRate.toFixed(1)}%</td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  )
}
