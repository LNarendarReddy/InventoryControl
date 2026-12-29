import { ChevronRight, PanelLeftClose, PanelLeftOpen, Search } from 'lucide-react'
import { useEffect, useMemo, useRef, useState } from 'react'
import { NavLink, useLocation } from 'react-router'
import { Button } from '@/components/ui/button'
import { SearchField } from '@/components/SearchField'
import { matches } from '@/lib/use-media'
import { cn } from '@/lib/utils'

// The first menu was that of the reports. The key stays, so users keep their choice.
const collapsedKey = 'nsretail-report-menu'

export interface MenuItem {
  id: string
  title: string
  available: boolean
  children: MenuItem[]
}

interface Props {
  /** First part of the address, such as reports. */
  moduleId: string
  title: string
  items: MenuItem[]
  /** Groups that are open at first. Without it all are open. */
  openAtFirst?: string[]
  filled?: boolean
}

/** Keeps the items that match, with the levels above them. A matching group keeps everything in it. */
function matching(items: MenuItem[], text: string): MenuItem[] {
  return items.flatMap((item) => {
    if (item.title.toLowerCase().includes(text)) return [item]
    const children = matching(item.children, text)
    return children.length > 0 ? [{ ...item, children }] : []
  })
}

/** The menu on the left of a module: search, groups, and a button that makes it narrow. */
export function SideMenu({ moduleId, title, items, openAtFirst, filled }: Props) {
  const { pathname } = useLocation()
  const current = pathname.split('/')[2] ?? ''
  const [collapsed, setCollapsed] = useState(() => localStorage.getItem(collapsedKey) === 'closed')
  const [search, setSearch] = useState('')
  const [open, setOpen] = useState(() => new Set(openAtFirst ?? items.map((item) => item.id)))
  const searchBox = useRef<HTMLInputElement>(null)
  const text = search.trim().toLowerCase()
  const shown = useMemo(() => (text ? matching(items, text) : items), [items, text])

  // Open the levels above the current entry, also when it was reached by its address. On a small screen the menu covers the page, so it closes.
  useEffect(() => {
    if (!current) return
    const parts = current.split('.')
    setOpen((old) => new Set([...old, ...parts.slice(0, -1).map((_, i) => parts.slice(0, i + 1).join('.'))]))
    if (matches('(width < 64rem)')) setCollapsed(true)
  }, [current])

  const collapse = (value: boolean) => {
    setCollapsed(value)
    localStorage.setItem(collapsedKey, value ? 'closed' : 'open')
  }
  const toggle = (id: string) => setOpen((old) => {
    const next = new Set(old)
    if (!next.delete(id)) next.add(id)
    return next
  })

  if (collapsed)
    return (
      <aside className="flex w-13 shrink-0 flex-col items-center gap-1 border-r bg-sidebar py-3">
        <Button variant="ghost" size="icon-sm" aria-label="Open the menu" title={`Open the ${title} menu`} onClick={() => collapse(false)}><PanelLeftOpen /></Button>
        <Button variant="ghost" size="icon-sm" aria-label={`Search ${title}`} title={`Search ${title}`}
          onClick={() => { collapse(false); setTimeout(() => searchBox.current?.focus()) }}><Search /></Button>
      </aside>
    )

  const render = (item: MenuItem, level: number) => {
    const indent = { paddingLeft: 8 + level * 12 }
    if (item.children.length === 0)
      return (
        <li key={item.id}>
          <NavLink to={`/${moduleId}/${item.id}`} style={indent} title={item.available ? undefined : 'Not on the web yet'}
            className={({ isActive }) => cn('flex min-h-9 items-center rounded-md py-2 pr-2 font-medium hover:bg-accent', !item.available && 'text-muted-foreground',
              isActive && 'font-bold', isActive && (filled ? 'bg-primary text-primary-foreground hover:bg-primary-hover' : 'bg-selected text-selected-foreground hover:bg-selected-hover'))}>
            <span className="ml-5">{item.title}</span>
          </NavLink>
        </li>
      )
    const isOpen = text !== '' || open.has(item.id)
    return (
      <li key={item.id}>
        <button type="button" aria-expanded={isOpen} onClick={() => toggle(item.id)} style={indent}
          className={cn('flex min-h-9 w-full items-center gap-1 rounded-md py-2 pr-2 text-left hover:bg-accent', level === 0 ? 'font-bold' : 'font-semibold text-muted-foreground')}>
          <ChevronRight className={cn('size-4 shrink-0 text-muted-foreground transition-transform', isOpen && 'rotate-90')} />
          {item.title}
        </button>
        {isOpen && <ul>{item.children.map((child) => render(child, level + 1))}</ul>}
      </li>
    )
  }

  return (
    <aside className="flex w-52 shrink-0 flex-col border-r bg-sidebar max-lg:absolute max-lg:inset-y-0 max-lg:left-0 max-lg:z-30 max-lg:w-72 max-lg:shadow-modal">
      <div className="flex items-center gap-1 pt-3 pr-3 pl-5">
        <p className="min-w-0 flex-1 truncate type-card">{title}</p>
        <Button variant="ghost" size="icon-sm" aria-label="Close the menu" title={`Close the ${title} menu`} onClick={() => collapse(true)}><PanelLeftClose /></Button>
      </div>
      <SearchField label={`Search ${title}`} className="px-3 py-3 [&>svg]:left-6" ref={searchBox} value={search} onChange={(event) => setSearch(event.target.value)} />
      <nav aria-label={title} className="min-h-0 flex-1 overflow-y-auto px-3 pt-0.5 pb-3">
        <ul>{shown.map((item) => render(item, 0))}</ul>
        {shown.length === 0 && <p className="px-2 py-3 text-muted-foreground">Nothing matches.</p>}
      </nav>
    </aside>
  )
}
