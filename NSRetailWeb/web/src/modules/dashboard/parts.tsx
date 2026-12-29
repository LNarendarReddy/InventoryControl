import { Table2 } from 'lucide-react'
import { useCallback, useLayoutEffect, useRef, useState, type ReactNode } from 'react'
import { createPortal } from 'react-dom'
import { cn } from '@/lib/utils'
import { ExpandButton, useExpanded, useSection } from './expand'

/** Shown inside one section while its own figures are read. The other sections stay as they are. */
export const Progress = ({ label = 'Loading' }: { label?: string }) => (
  <div role="progressbar" aria-label={label} className="progress"><span /></div>
)

export interface TableView { head: string[]; rows: (string | number)[][]; /** Totals, always in view below the rows. */ foot?: string[] }

interface CardProps {
  id: string
  title: string
  note?: string
  /** The same figures as a table, for reading exact values. */
  table?: TableView
  actions?: ReactNode
  /** The figures on screen are the earlier ones, so they are hidden behind a progress bar. */
  busy?: boolean
  className?: string
  children: ReactNode
}

export function Card({ id, title, note, table, actions, busy, className, children }: CardProps) {
  const [asTable, setAsTable] = useState(false)
  const { expanded, hidden } = useSection(id)
  return (
    <section className={cn('flex min-w-0 flex-col rounded-xl border bg-card p-4', className, hidden && 'hidden', expanded && 'expanded min-h-0 flex-1')}>
      <div className="mb-3 flex flex-wrap items-start gap-x-3 gap-y-1">
        <div className="min-w-0 flex-1">
          <h2 className={cn('font-semibold', expanded && 'text-lg')}>{title}</h2>
          {note && <p className="text-xs text-muted-foreground">{note}</p>}
        </div>
        {actions}
        {table && (
          <button type="button" aria-pressed={asTable} onClick={() => setAsTable(!asTable)}
            className="flex items-center gap-1 rounded px-1.5 py-1 text-xs text-muted-foreground outline-none hover:bg-accent focus-visible:ring-2 focus-visible:ring-ring">
            <Table2 className="size-3.5" /> {asTable ? 'Chart' : 'Table'}
          </button>
        )}
        <ExpandButton id={id} title={title} />
      </div>
      {busy && <Progress label={`Loading ${title}`} />}
      <div aria-busy={busy} className={cn('min-h-0 flex-1', expanded && 'flex flex-col overflow-y-auto', busy && 'stale')}>
        {asTable && table ? <DataTable {...table} /> : children}
      </div>
    </section>
  )
}

function DataTable({ head, rows, foot }: TableView) {
  return (
    <div className={cn('overflow-auto', useExpanded() ? 'min-h-0 flex-1' : 'max-h-72')}>
      <table className="w-full text-xs tabular-nums">
        <thead className="sticky top-0 bg-card">
          <tr>{head.map((name, i) => <th key={name} className={cn('border-b px-2 py-1.5 font-medium', i ? 'text-right' : 'text-left')}>{name}</th>)}</tr>
        </thead>
        <tbody>
          {rows.map((row, index) => (
            <tr key={index} className="border-b last:border-0">
              {row.map((value, i) => <td key={i} className={cn('px-2 py-1', i && 'text-right')}>{value}</td>)}
            </tr>
          ))}
        </tbody>
        {foot && (
          <tfoot className="sticky bottom-0 bg-card font-semibold">
            <tr>{foot.map((value, i) => <td key={i} className={cn('border-t px-2 py-1.5', i && 'text-right')}>{value}</td>)}</tr>
          </tfoot>
        )}
      </table>
    </div>
  )
}

export const Total = ({ label = 'Total', value }: { label?: string; value: string }) => (
  <p className="mt-2 flex justify-between gap-3 border-t pt-2 font-semibold"><span>{label}</span><span className="tabular-nums">{value}</span></p>
)

export interface TipRow { label: string; value: string; color?: string }
interface Tip { x: number; y: number; title: string; rows: TipRow[] }

/** One tooltip for a chart. It follows the pointer, or sits at the element that has the keyboard focus. */
export function useTip() {
  const [tip, setTip] = useState<Tip>()
  const show = useCallback((at: { clientX: number; clientY: number } | Element, title: string, rows: TipRow[]) => {
    if (at instanceof Element) {
      const box = at.getBoundingClientRect()
      setTip({ x: box.left + box.width / 2, y: box.top + box.height / 2, title, rows })
    } else setTip({ x: at.clientX, y: at.clientY, title, rows })
  }, [])
  const hide = useCallback(() => setTip(undefined), [])
  return { show, hide, node: tip && createPortal(<TipBox {...tip} />, document.body) }
}

function TipBox({ x, y, title, rows }: Tip) {
  const box = useRef<HTMLDivElement>(null)
  const [size, setSize] = useState({ width: 200, height: 80 })
  useLayoutEffect(() => {
    const { offsetWidth: width, offsetHeight: height } = box.current!
    setSize((old) => (old.width === width && old.height === height ? old : { width, height }))
  }, [title, rows])
  const left = x + 14 + size.width > window.innerWidth ? x - 14 - size.width : x + 14
  const top = Math.min(Math.max(8, y - size.height / 2), window.innerHeight - size.height - 8)
  return (
    <div ref={box} role="tooltip" className="pointer-events-none fixed z-50 rounded-md border bg-popover px-3 py-2 text-xs shadow-lg" style={{ left: Math.max(8, left), top }}>
      <p className="mb-1 text-muted-foreground">{title}</p>
      {rows.map((row) => (
        <p key={row.label} className="flex items-center gap-2 whitespace-nowrap">
          {row.color && <span className="h-0.5 w-3 rounded" style={{ background: row.color }} />}
          <span className="font-semibold tabular-nums">{row.value}</span>
          <span className="text-muted-foreground">{row.label}</span>
        </p>
      ))}
    </div>
  )
}

export function useSize() {
  const ref = useRef<HTMLDivElement>(null)
  const [size, setSize] = useState({ width: 0, height: 0 })
  useLayoutEffect(() => {
    const observer = new ResizeObserver(([entry]) => setSize({ width: entry.contentRect.width, height: entry.contentRect.height }))
    observer.observe(ref.current!)
    return () => observer.disconnect()
  }, [])
  return [ref, size] as const
}

export const Legend = ({ items }: { items: { name: string; color: string }[] }) => (
  <ul className="flex flex-wrap gap-x-4 gap-y-1 text-xs text-muted-foreground">
    {items.map(({ name, color }) => (
      <li key={name} className="flex items-center gap-1.5"><span className="size-2.5 rounded-[3px]" style={{ background: color }} />{name}</li>
    ))}
  </ul>
)
