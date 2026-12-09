import type { ReactNode } from 'react'
import { GameDetailPage } from './pages/GameDetailPage'
import { MyGamesPage } from './pages/MyGamesPage'
import { SampleStatsPage } from './pages/SampleStatsPage'
import { paths, usePageTitle, useRoute } from './router'

/** The layout (top menu) and the page the URL hash points at. */
export default function App() {
  const route = useRoute()

  return (
    <>
      <nav className="topbar" aria-label="Main">
        <div className="topbar-inner">
          <a className="brand" href={paths.games}>AoE2 Coach</a>
          <div className="nav-links">
            <NavLink href={paths.games} active={route.page === 'games' || route.page === 'game'}>My games</NavLink>
            <NavLink href={paths.sample} active={route.page === 'sample'}>Sample stats</NavLink>
          </div>
        </div>
      </nav>
      <main>
        {route.page === 'games' && <MyGamesPage />}
        {/* key: a new id is a new page, so its state (loaded game, errors) starts fresh. */}
        {route.page === 'game' && <GameDetailPage key={route.id} id={route.id} />}
        {route.page === 'sample' && <SampleStatsPage />}
        {route.page === 'notFound' && <NotFoundPage />}
      </main>
    </>
  )
}

function NavLink({ href, active, children }: { href: string; active: boolean; children: ReactNode }) {
  return (
    <a href={href} className={active ? 'active' : undefined} aria-current={active ? 'page' : undefined}>
      {children}
    </a>
  )
}

function NotFoundPage() {
  usePageTitle('Page not found')
  return (
    <section className="card">
      <h1>Page not found</h1>
      <p className="muted">That address isn't a page of AoE2 Coach. <a href={paths.games}>Go to My games</a>.</p>
    </section>
  )
}
