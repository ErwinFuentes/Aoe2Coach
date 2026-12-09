import { useState } from 'react'
import type { CivWinRate } from '../api'

/**
 * Diverging bar chart: each bar grows left (below 50%) or right (above 50%)
 * from a neutral 50% midline. Plain HTML/CSS, so it's easy to read and change.
 */
export function CivWinRateChart({ rows }: { rows: CivWinRate[] }) {
  const [hover, setHover] = useState<CivWinRate>()

  if (rows.length === 0) return <p className="muted">No games for this filter.</p>

  // Symmetric scale: the biggest deviation from 50% (min ±5 points) fills half the track.
  const maxDev = Math.max(5, ...rows.map(r => Math.abs(r.winRate - 50)))
  const scale = Math.ceil(maxDev / 5) * 5

  return (
    <div className="chart" onMouseLeave={() => setHover(undefined)}>
      <div className="chart-axis">
        <span />
        <div className="axis-ticks">
          <span>{50 - scale}%</span><span>50%</span><span>{50 + scale}%</span>
        </div>
        <span />
      </div>

      {rows.map(r => {
        const dev = r.winRate - 50
        const width = (Math.abs(dev) / scale) * 50 // % of the full track
        const positive = dev >= 0
        return (
          <div
            key={r.civilizationId}
            className={`chart-row${hover?.civilizationId === r.civilizationId ? ' is-hover' : ''}${r.lowSample ? ' low-sample' : ''}`}
            onMouseEnter={() => setHover(r)}
          >
            <span className="chart-label">{r.civilization}</span>
            <div className="chart-track">
              <div className="chart-mid" />
              <div
                className={`chart-bar ${positive ? 'pos' : 'neg'}`}
                style={positive ? { left: '50%', width: `${width}%` } : { right: '50%', width: `${width}%` }}
              />
            </div>
            <span className="chart-value">{r.winRate.toFixed(1)}%</span>
          </div>
        )
      })}

      <div className="chart-tooltip" aria-live="polite">
        {hover ? (
          <>
            <strong>{hover.civilization}</strong> <span className="muted">({hover.specialty})</span>
            {' · '}{hover.wins} wins / {hover.games} games · <strong>{hover.winRate.toFixed(1)}%</strong>
            {hover.lowSample && <span className="muted"> · too few games to trust</span>}
          </>
        ) : (
          <span className="muted">Hover a bar for details</span>
        )}
      </div>
    </div>
  )
}
