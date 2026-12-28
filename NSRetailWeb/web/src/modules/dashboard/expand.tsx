import { Maximize2, Minimize2 } from 'lucide-react'
import { createContext, useCallback, useContext, useEffect, useLayoutEffect, useRef, type RefObject } from 'react'

interface Expansion {
  /** The section that fills the page. The other sections are hidden meanwhile. */
  id?: string
  set: (id?: string) => void
}

export const ExpansionContext = createContext<Expansion>({ set: () => {} })

export function useSection(id: string) {
  const { id: open, set } = useContext(ExpansionContext)
  const expanded = open === id
  return { expanded, hidden: open !== undefined && !expanded, toggle: () => set(expanded ? undefined : id) }
}

/** For the content of a section: true while that section fills the page. */
export const useExpanded = () => useContext(ExpansionContext).id !== undefined

export function ExpandButton({ id, title }: { id: string; title: string }) {
  const { expanded, toggle } = useSection(id)
  const Icon = expanded ? Minimize2 : Maximize2
  const label = expanded ? 'Minimize (Esc)' : 'Expand'
  return (
    <button type="button" data-expand={id} title={label} aria-label={`${label}: ${title}`} aria-expanded={expanded} onClick={toggle}
      className="flex shrink-0 items-center gap-1 rounded p-1.5 text-xs text-muted-foreground outline-none hover:bg-accent hover:text-foreground focus-visible:ring-2 focus-visible:ring-ring">
      <Icon className="size-3.5" />{expanded && 'Minimize'}
    </button>
  )
}

/** Esc minimizes, and the page returns to the place where the section was expanded. */
export function useExpansion(id: string | undefined, set: (id?: string) => void, scroller: RefObject<HTMLElement | null>) {
  const last = useRef(id)
  const place = useRef<number>(undefined)

  useLayoutEffect(() => {
    const before = last.current
    last.current = id
    if (before === id || !scroller.current) return
    const button = scroller.current.querySelector<HTMLElement>(`[data-expand="${id ?? before}"]`)
    if (id) scroller.current.scrollTop = 0
    else if (place.current !== undefined) scroller.current.scrollTop = place.current
    else button?.scrollIntoView({ block: 'center' })
    button?.focus({ preventScroll: true })
  }, [id, scroller])

  useEffect(() => {
    if (!id) return
    const onKey = (event: KeyboardEvent) => { if (event.key === 'Escape' && !event.defaultPrevented) set(undefined) }
    window.addEventListener('keydown', onKey)
    return () => window.removeEventListener('keydown', onKey)
  }, [id, set])

  return useCallback((next?: string) => {
    if (next) place.current = scroller.current?.scrollTop
    set(next)
  }, [set, scroller])
}
