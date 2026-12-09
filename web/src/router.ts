import { useEffect, useState } from 'react'

/**
 * Navigation by hand, no router library. The page lives in the URL hash (#/games/12), so links, the back
 * button and a page refresh all work, and the browser never asks the server for another page.
 */
export type Route =
  | { page: 'games' }
  | { page: 'game'; id: number }
  | { page: 'sample' }
  | { page: 'notFound' }

/** Every link in the app comes from here, so a route is spelled in one place. */
export const paths = {
  games: '#/games',
  game: (id: number) => `#/games/${id}`,
  sample: '#/sample',
}

/** "#/games/12" → { page: 'game', id: 12 }. An empty hash is the start page. */
export function parseRoute(hash: string): Route {
  const parts = hash.replace(/^#\/?/, '').split('/').filter(Boolean)
  if (parts.length === 0 || (parts.length === 1 && parts[0] === 'games')) return { page: 'games' }
  if (parts.length === 2 && parts[0] === 'games' && /^\d+$/.test(parts[1])) return { page: 'game', id: Number(parts[1]) }
  if (parts.length === 1 && parts[0] === 'sample') return { page: 'sample' }
  return { page: 'notFound' }
}

/** The current page. Re-renders when the hash changes: a link, back/forward, or a typed URL. */
export function useRoute(): Route {
  const [route, setRoute] = useState(() => parseRoute(window.location.hash))
  useEffect(() => {
    const onChange = () => {
      setRoute(parseRoute(window.location.hash))
      window.scrollTo(0, 0) // a new page starts at the top, like a real page load
    }
    window.addEventListener('hashchange', onChange)
    return () => window.removeEventListener('hashchange', onChange)
  }, [])
  return route
}

/** Go to a page from code (e.g. a clicked table row). Links use a plain <a href={paths.x}>. */
export function navigate(href: string) {
  window.location.hash = href
}

/** The browser tab's title for the open page. */
export function usePageTitle(title: string) {
  useEffect(() => { document.title = `${title} · AoE2 Coach` }, [title])
}
