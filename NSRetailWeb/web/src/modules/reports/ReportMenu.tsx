import { ChevronRight, PanelLeftClose, PanelLeftOpen, Search } from 'lucide-react'
import { useEffect, useMemo, useRef, useState } from 'react'
import { NavLink, useLocation } from 'react-router'
import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { cn } from '@/lib/utils'
import type { MenuItem } from './types'

const collapsedKey = 'nsretail-report-menu'

/** Keeps the items that match, with the levels above them. A matching group keeps everything in it. */
function matching(items: MenuItem[], text: string): MenuItem[] {
  return items.flatMap((item) => {
    if (item.title.toLowerCase().includes(text)) return [item]
    const children = matching(item.children, text)
    return children.length > 0 ? [{ ...item, children }] : []
  })
}

export function ReportMenu({ items }: { items: MenuItem[] }) {
  const { pathname } = useLocation()
  const current = pathname.split('/')[2] ?? ''
  const [collapsed, setCollapsed] = useState(() => localStorage.getItem(collapsedKey) === 'closed')
  const [search, setSearch] = useState('')
  const [open, setOpen] = useState(() => new Set(['stock', 'stock.stock-reports', 'stock.transaction-reports']))
  const searchBox = useRef<HTMLInputElement>(null)
  const text = search.trim().toLowerCase()
  const shown = useMemo(() => (text ? matching(items, text) : items), [items, text])

  // Open the levels above the current report, also when it was reached by its address. On a phone the list covers the report, so it closes.
  useEffect(() => {
    const parts = current.split('.')
    if (parts.length < 2) return
    setOpen((old) => new Set([...old, ...parts.slice(0, -1).map((_, i) => parts.slice(0, i + 1).join('.'))]))
    if (window.matchMedia('(width < 48rem)').matches) setCollapsed(true)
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
      <aside className="flex w-11 shrink-0 flex-col items-center gap-1 border-r bg-card py-2">
        <Button variant="ghost" size="icon-sm" aria-label="Open the report menu" title="Open the report menu" onClick={() => collapse(false)}><PanelLeftOpen /></Button>
        <Button variant="ghost" size="icon-sm" aria-label="Search reports" title="Search reports"
          onClick={() => { collapse(false); setTimeout(() => searchBox.current?.focus()) }}><Search /></Button>
      </aside>
    )

  const render = (item: MenuItem, level: number) => {
    const indent = { paddingLeft: 8 + level * 14 }
    if (item.children.length === 0)
      return (
        <li key={item.id}>
          <NavLink to={`/reports/${item.id}`} style={indent} title={item.available ? undefined : 'Not on the web yet'}
            className={({ isActive }) => cn('block rounded-md py-1.5 pr-2 leading-snug hover:bg-accent', !item.available && 'text-muted-foreground',
              isActive && 'bg-accent font-medium text-accent-foreground')}>
            <span className="ml-5 block">{item.title}</span>
          </NavLink>
        </li>
      )
    const isOpen = text !== '' || open.has(item.id)
    return (
      <li key={item.id}>
        <button type="button" aria-expanded={isOpen} onClick={() => toggle(item.id)} style={indent}
          className={cn('flex w-full items-center gap-1 rounded-md py-1.5 pr-2 text-left leading-snug hover:bg-accent', level === 0 && 'font-semibold')}>
          <ChevronRight className={cn('size-4 shrink-0 text-muted-foreground transition-transform', isOpen && 'rotate-90')} />
          {item.title}
        </button>
        {isOpen && <ul>{item.children.map((child) => render(child, level + 1))}</ul>}
      </li>
    )
  }

  return (
    <aside className="flex w-66 shrink-0 flex-col border-r bg-card max-md:absolute max-md:inset-y-0 max-md:left-0 max-md:z-30 max-md:shadow-xl">
      <div className="flex items-center gap-1 p-2">
        <div className="relative flex-1">
          <Search className="pointer-events-none absolute top-2 left-2 size-4 text-muted-foreground" />
          <Input ref={searchBox} value={search} onChange={(event) => setSearch(event.target.value)} placeholder="Search reports" aria-label="Search reports" className="h-8 pl-8" />
        </div>
        <Button variant="ghost" size="icon-sm" aria-label="Close the report menu" title="Close the report menu" onClick={() => collapse(true)}><PanelLeftClose /></Button>
      </div>
      <nav aria-label="Reports" className="min-h-0 flex-1 overflow-y-auto px-2 pb-3">
        <ul>{shown.map((item) => render(item, 0))}</ul>
        {shown.length === 0 && <p className="px-2 py-3 text-muted-foreground">No report matches.</p>}
      </nav>
    </aside>
  )
}
