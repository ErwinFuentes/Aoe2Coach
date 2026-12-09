import type { PlayerMetrics } from '../api'
import { clock } from '../format'

export type TimelineRow = { name: string; you: boolean; metrics: PlayerMetrics | null }

const ages = [
  { label: 'Feudal', click: (m: PlayerMetrics) => m.feudalClickSeconds, reached: (m: PlayerMetrics) => m.feudalSeconds },
  { label: 'Castle', click: (m: PlayerMetrics) => m.castleClickSeconds, reached: (m: PlayerMetrics) => m.castleSeconds },
  { label: 'Imperial', click: (m: PlayerMetrics) => m.imperialClickSeconds, reached: (m: PlayerMetrics) => m.imperialSeconds },
]

/**
 * One bar per player on the same game-time scale: the research (click → reached) as a shaded block, a line
 * where the age was reached, a dot for Loom. Plain HTML/CSS with % positions, like the win-rate chart.
 */
export function AgeTimeline({ rows, durationSeconds }: { rows: TimelineRow[]; durationSeconds: number }) {
  // The scale covers the whole game, and never cuts off an event the replay says happened later.
  const events = rows.flatMap(r => (r.metrics ? ages.flatMap(a => [a.click(r.metrics!), a.reached(r.metrics!)]) : []))
  const total = Math.max(60, durationSeconds, ...events.filter((s): s is number => s != null))
  const pct = (s: number) => `${(s / total) * 100}%`
  const step = total <= 3600 ? 300 : 600
  const ticks = Array.from({ length: Math.floor(total / step) + 1 }, (_, i) => i * step)

  return (
    <div className="timeline">
      <div className="tl-legend" aria-hidden="true">
        <span><i className="tl-key research" />researching</span>
        <span><i className="tl-key reached" />age reached</span>
        <span><i className="tl-key loom" />Loom</span>
      </div>
      <div className="tl-grid">
        {rows.map((r, i) => (
          // Index key: the rows never reorder, and two players can share a name (two AIs).
          <TimelineRowView key={i} row={r} total={total} pct={pct} />
        ))}
        <div />
        <div className="tl-axis" aria-hidden="true">
          {ticks.map(t => (
            <span key={t} style={{ left: pct(t) }} className={t === 0 ? 'first' : t / total > 0.98 ? 'last' : undefined}>
              {clock(t)}
            </span>
          ))}
        </div>
      </div>
    </div>
  )
}

function TimelineRowView({ row, total, pct }: { row: TimelineRow; total: number; pct: (s: number) => string }) {
  const m = row.metrics
  const summary = m
    ? ages.map(a => a.reached(m)).some(s => s != null)
      ? ages.filter(a => a.reached(m) != null).map(a => `${a.label} ${clock(a.reached(m)!)}`).join(', ')
      : 'stayed in Dark Age'
    : 'no metrics yet'

  return (
    <>
      <div className="tl-name">
        {row.name}{row.you && <span className="muted"> (you)</span>}
      </div>
      <div className="tl-track" role="img" aria-label={`${row.name}: ${summary}`}>
        {!m && <span className="tl-empty">No metrics yet</span>}
        {m && ages.map(a => {
          const click = a.click(m)
          const reached = a.reached(m)
          return (
            <span key={a.label}>
              {click != null && (
                <span
                  className={`tl-research${reached == null ? ' unfinished' : ''}`}
                  style={{ left: pct(click), width: pct((reached ?? total) - click) }}
                  title={reached != null
                    ? `${a.label}: clicked ${clock(click)}, reached ${clock(reached)}`
                    : `${a.label}: clicked ${clock(click)}; the game ended first`}
                />
              )}
              {reached != null && (
                <>
                  <span className="tl-reached" style={{ left: pct(reached) }} />
                  {/* Near the right edge the label goes on the left of its line, so it isn't cut off. */}
                  <span
                    className={`tl-label${reached / total > 0.82 ? ' flip' : ''}`}
                    style={reached / total > 0.82 ? { right: pct(total - reached) } : { left: pct(reached) }}
                  >
                    {a.label} {clock(reached)}
                  </span>
                </>
              )}
            </span>
          )
        })}
        {m?.loomSeconds != null && (
          <span className="tl-loom" style={{ left: pct(m.loomSeconds) }} title={`Loom ${clock(m.loomSeconds)}`} />
        )}
      </div>
    </>
  )
}
