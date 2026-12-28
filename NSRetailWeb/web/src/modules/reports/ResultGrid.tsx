import {
  columnFilteringFeature, columnGroupingFeature, columnOrderingFeature, columnPinningFeature, columnResizingFeature,
  columnSizingFeature, columnVisibilityFeature, constructAggregationFn, createExpandedRowModel, createFilteredRowModel,
  createGroupedRowModel, createSortedRowModel, globalFilteringFeature, rowAggregationFeature, rowExpandingFeature,
  rowSortingFeature, tableFeatures, useTable, type Column, type ColumnDef, type FilterFn, type Row, type SortFn, type Updater,
} from '@tanstack/react-table'
import { useVirtualizer } from '@tanstack/react-virtual'
import {
  ArrowDown, ArrowUp, ChevronRight, Columns3, Download, EyeOff, Filter, Group, ListRestart, Loader2, MoreVertical, Pin, PinOff, Save, Search, X,
} from 'lucide-react'
import { useDeferredValue, useEffect, useMemo, useRef, useState, type CSSProperties } from 'react'
import { useSession } from '@/app/session'
import { Button } from '@/components/ui/button'
import { Checkbox } from '@/components/ui/checkbox'
import {
  DropdownMenu, DropdownMenuContent, DropdownMenuItem, DropdownMenuSeparator, DropdownMenuTrigger,
} from '@/components/ui/dropdown-menu'
import { Input } from '@/components/ui/input'
import { Popover, PopoverContent, PopoverTrigger } from '@/components/ui/popover'
import { messageOf, post } from '@/lib/api'
import { cn } from '@/lib/utils'
import { formatDate, formatTime } from './dates'
import { defaultLayout, loadLayout, removeLayout, saveLayout, type GridLayout } from './grid-layout'
import type { ReportColumn, ReportResult, ReportRow, Value } from './types'

const rowHeight = 30

/** Adds without the small errors of binary fractions. The procedures return at most six decimals. */
function add(values: Iterable<unknown>) {
  let sum = 0
  for (const value of values) if (typeof value === 'number') sum += value
  return Math.round(sum * 1e6) / 1e6
}

const features = tableFeatures({
  columnFilteringFeature, globalFilteringFeature, columnGroupingFeature, columnOrderingFeature, columnPinningFeature,
  columnSizingFeature, columnResizingFeature, columnVisibilityFeature, rowAggregationFeature, rowExpandingFeature, rowSortingFeature,
  filteredRowModel: createFilteredRowModel(),
  groupedRowModel: createGroupedRowModel(),
  sortedRowModel: createSortedRowModel(),
  expandedRowModel: createExpandedRowModel(),
})
type Features = typeof features
type GridRow = Row<Features, ReportRow>
type GridColumn = Column<Features, ReportRow>

const total = constructAggregationFn({ aggregate: ({ rows, getValue }) => add(rows.map((row) => getValue(row))) })

const numbers = new Intl.NumberFormat('en-IN', { maximumFractionDigits: 4 })
const totals = new Intl.NumberFormat('en-IN', { maximumFractionDigits: 2 })

function display(value: Value | undefined, column: ReportColumn, periodicity: string | null) {
  if (value === null || value === undefined) return ''
  if (typeof value === 'boolean') return value ? 'Yes' : 'No'
  if (typeof value === 'number') return numbers.format(value)
  if (column.type === 'date') return formatDate(value, column.name === 'PERIODOCITY' ? periodicity : undefined)
  if (column.type === 'time') return formatTime(value)
  return value
}

/** Text: contains. Numbers: also >, >=, <, <= and =, such as >100. */
function matches(value: Value | undefined, shown: string, filter: string) {
  const text = filter.trim().toLowerCase()
  const compare = typeof value === 'number' ? /^(>=|<=|>|<|=)\s*(-?[\d.]+)$/.exec(text.replaceAll(',', '')) : null
  if (!compare) return shown.toLowerCase().includes(text) || (typeof value === 'number' && String(value).includes(text))
  const number = Number(compare[2])
  switch (compare[1]) {
    case '>': return (value as number) > number
    case '>=': return (value as number) >= number
    case '<': return (value as number) < number
    case '<=': return (value as number) <= number
    default: return value === number
  }
}

const collator = new Intl.Collator('en', { numeric: true, sensitivity: 'base' })
const sortValues: SortFn<Features, ReportRow> = (a, b, id) => {
  const x = a.getValue<Value>(id), y = b.getValue<Value>(id)
  if (x === y) return 0
  if (x === null || x === undefined) return -1
  if (y === null || y === undefined) return 1
  return typeof x === 'number' && typeof y === 'number' ? x - y : collator.compare(String(x), String(y))
}

function leaves(rows: GridRow[], into: GridRow[] = []) {
  for (const row of rows) row.subRows.length > 0 ? leaves(row.subRows, into) : into.push(row)
  return into
}

const widthOf = (column: ReportColumn) =>
  column.name === 'ITEMNAME' ? 280 : Math.min(260, Math.max(column.type === 'number' ? 105 : 115, column.title.length * 7.5 + 44))

interface Props {
  reportId: string
  title: string
  result: ReportResult
  seconds?: number
}

export function ResultGrid({ reportId, title, result, seconds }: Props) {
  const user = useSession().data?.user.userName ?? ''
  const [layout, setLayout] = useState<GridLayout>(() => loadLayout(user, reportId, result.columns))
  const [filters, setFilters] = useState<{ id: string; value: unknown }[]>([])
  const [filterRow, setFilterRow] = useState(false)
  const [search, setSearch] = useState('')
  const globalFilter = useDeferredValue(search)
  const deferredFilters = useDeferredValue(filters)
  const [message, setMessage] = useState<{ text: string; error?: boolean }>()
  const [exporting, setExporting] = useState(false)
  const [dragged, setDragged] = useState<string>()
  const scroller = useRef<HTMLDivElement>(null)

  const info = useMemo(() => new Map(result.columns.map((column) => [column.name, column])), [result])
  const columns = useMemo(() => {
    const filterFn: FilterFn<Features, ReportRow> = (row, id, filter) => {
      const value = row.getValue<Value>(id)
      return matches(value, display(value, info.get(id)!, result.periodicity), String(filter))
    }
    return result.columns.map((column, index): ColumnDef<Features, ReportRow> => ({
      id: column.name,
      accessorFn: (row) => row[index],
      size: widthOf(column),
      minSize: 60,
      filterFn,
      sortFn: sortValues,
      aggregationFn: column.total ? total : undefined,
      enableGlobalFilter: !column.hidden,
    }))
  }, [result, info])

  const change = <K extends keyof GridLayout>(name: K) => (updater: Updater<GridLayout[K]>) =>
    setLayout((old) => ({ ...old, [name]: typeof updater === 'function' ? (updater as (value: GridLayout[K]) => GridLayout[K])(old[name]) : updater }))

  const table = useTable({
    features,
    columns,
    data: result.rows,
    state: { ...layout, columnFilters: deferredFilters, globalFilter },
    onColumnOrderChange: change('columnOrder'),
    onColumnVisibilityChange: change('columnVisibility'),
    onColumnSizingChange: change('columnSizing'),
    onColumnPinningChange: change('columnPinning'),
    onSortingChange: change('sorting'),
    onGroupingChange: change('grouping'),
    globalFilterFn: (row, id, filter) => {
      const value = row.getValue<Value>(id)
      return matches(value, display(value, info.get(id)!, result.periodicity), String(filter))
    },
    getColumnCanGlobalFilter: () => true,
    groupedColumnMode: 'reorder',
    columnResizeMode: 'onChange',
    autoResetExpanded: false,
  })

  const rows = table.getRowModel().rows
  const filteredRows = table.getFilteredRowModel().rows
  const visible = table.getVisibleLeafColumns()
  const width = table.getTotalSize()
  const sums = useMemo(() => new Map(result.columns.map((column, index) => [column.name, index] as const)
    .filter(([name]) => info.get(name)!.total)
    .map(([name, index]) => [name, add(filteredRows.map((row) => row.original[index]))])), [filteredRows, result, info])

  const virtualizer = useVirtualizer({
    count: rows.length,
    getScrollElement: () => scroller.current,
    estimateSize: () => rowHeight,
    overscan: 12,
  })

  useEffect(() => {
    if (!message || message.error) return
    const timer = setTimeout(() => setMessage(undefined), 4000)
    return () => clearTimeout(timer)
  }, [message])

  const cellStyle = (column: GridColumn): CSSProperties => {
    const pinned = column.getIsPinned() === 'start'
    return { width: column.getSize(), ...(pinned && { position: 'sticky', insetInlineStart: column.getStart('start'), zIndex: 1 }) }
  }
  const freezeUpTo = (id: string) => {
    const names = visible.map((column) => column.id)
    change('columnPinning')({ start: names.slice(0, names.indexOf(id) + 1), end: [] })
  }
  // The group row also shows the number of records, so the column gets some more room.
  const toggleGroup = (column: GridColumn) => {
    if (!column.getIsGrouped()) change('columnSizing')((old) => ({ ...old, [column.id]: Math.max(column.getSize(), 200) }))
    column.toggleGrouping()
  }
  const moveColumn = (from: string, to: string) => change('columnOrder')((order) => {
    const next = order.filter((name) => name !== from)
    next.splice(order.indexOf(to), 0, from)
    return next
  })

  const exportExcel = async () => {
    setExporting(true)
    setMessage(undefined)
    try {
      const changed = globalFilter !== '' || deferredFilters.length > 0 || layout.sorting.length > 0 || layout.grouping.length > 0
      const response = await post(`/reports/results/${result.resultId}/excel`, {
        columns: visible.map((column) => column.id),
        rows: changed ? leaves(table.getSortedRowModel().rows).map((row) => row.index) : null,
      })
      const url = URL.createObjectURL(await response.blob())
      Object.assign(document.createElement('a'), { href: url, download: `${title}.xlsx` }).click()
      setTimeout(() => URL.revokeObjectURL(url), 10_000)
    } catch (error) {
      setMessage({ text: messageOf(error), error: true })
    } finally {
      setExporting(false)
    }
  }

  const count = filteredRows.length === result.rows.length ? totals.format(result.rows.length)
    : `${totals.format(filteredRows.length)} of ${totals.format(result.rows.length)}`

  return (
    <div className="flex h-full flex-col">
      <div className="flex flex-wrap items-center gap-2 border-b px-4 py-1.5">
        <div className="relative w-56">
          <Search className="pointer-events-none absolute top-2 left-2 size-4 text-muted-foreground" />
          <Input value={search} onChange={(event) => setSearch(event.target.value)} placeholder="Find in results" aria-label="Find in results" className="h-8 bg-card pl-8" />
        </div>
        <Button variant="outline" size="sm" aria-pressed={filterRow} className={cn(filterRow && 'bg-accent')}
          onClick={() => { setFilterRow(!filterRow); if (filterRow) setFilters([]) }}><Filter /> Column filters</Button>
        <Popover>
          <PopoverTrigger asChild><Button variant="outline" size="sm"><Columns3 /> Columns</Button></PopoverTrigger>
          <PopoverContent align="start" className="max-h-96 w-72 overflow-y-auto p-2">
            {result.columns.filter((column) => !column.name.endsWith('ID')).map((column) => (
              <label key={column.name} className="flex items-center gap-2 rounded-sm px-1.5 py-1 hover:bg-accent">
                <Checkbox checked={layout.columnVisibility[column.name] !== false}
                  onCheckedChange={(on) => change('columnVisibility')((old) => ({ ...old, [column.name]: on === true }))} />
                {column.title}
              </label>
            ))}
          </PopoverContent>
        </Popover>
        {layout.grouping.map((name) => (
          <span key={name} className="flex h-8 items-center gap-1 rounded-md bg-accent pr-1 pl-2.5 text-accent-foreground">
            Grouped by {info.get(name)?.title}
            <Button variant="ghost" size="icon-xs" aria-label={`Remove group ${info.get(name)?.title}`}
              onClick={() => change('grouping')((old) => old.filter((other) => other !== name))}><X /></Button>
          </span>
        ))}
        <div className="ml-auto flex flex-wrap items-center gap-2">
          {message?.error && <span role="alert" className="text-destructive">{message.text}</span>}
          <span role="status" className="text-muted-foreground tabular-nums">{message && !message.error ? message.text : `Record count : ${count}${seconds === undefined ? '' : `, ${seconds.toFixed(1)} s`}`}</span>
          <Button variant="outline" size="sm" onClick={() => { saveLayout(user, reportId, layout); setMessage({ text: 'Layout saved.' }) }}><Save /> Save layout</Button>
          <Button variant="outline" size="icon-sm" aria-label="Reset layout" title="Reset layout"
            onClick={() => { removeLayout(user, reportId); setLayout(defaultLayout(result.columns)); setMessage({ text: 'Layout reset.' }) }}><ListRestart /></Button>
          <Button variant="outline" size="sm" onClick={exportExcel} disabled={exporting || filteredRows.length === 0}>
            {exporting ? <Loader2 className="animate-spin" /> : <Download />} Excel
          </Button>
        </div>
      </div>

      <div ref={scroller} role="table" aria-label={title} aria-rowcount={rows.length} className="min-h-0 flex-1 overflow-auto bg-card text-[13px]">
        <div role="rowgroup" className="sticky top-0 z-10" style={{ width }}>
          <div role="row" className="flex border-b bg-secondary font-medium text-secondary-foreground">
            {table.getHeaderGroups()[0].headers.map((header) => {
              const { column } = header, about = info.get(column.id)!, sorted = column.getIsSorted()
              return (
                <div key={header.id} role="columnheader" aria-sort={sorted === 'asc' ? 'ascending' : sorted === 'desc' ? 'descending' : 'none'}
                  style={cellStyle(column)} className={cn('group relative flex shrink-0 items-stretch border-r bg-secondary', dragged === column.id && 'opacity-50')}
                  onDragOver={(event) => { if (dragged && dragged !== column.id) event.preventDefault() }}
                  onDrop={() => { if (dragged) moveColumn(dragged, column.id); setDragged(undefined) }}>
                  <button type="button" draggable onDragStart={() => setDragged(column.id)} onDragEnd={() => setDragged(undefined)}
                    onClick={column.getToggleSortingHandler()} title={about.title}
                    className={cn('flex min-w-0 flex-1 items-center gap-1 py-1.5 pl-2 text-left', about.type === 'number' && 'justify-end text-right')}>
                    <span className="line-clamp-2">{about.title}</span>
                    {sorted && (sorted === 'asc' ? <ArrowUp className="size-3.5 shrink-0" /> : <ArrowDown className="size-3.5 shrink-0" />)}
                  </button>
                  <DropdownMenu>
                    <DropdownMenuTrigger aria-label={`Options for ${about.title}`}
                      className="w-5 shrink-0 opacity-0 outline-none group-hover:opacity-100 focus-visible:opacity-100 data-[state=open]:opacity-100">
                      <MoreVertical className="size-3.5" />
                    </DropdownMenuTrigger>
                    <DropdownMenuContent align="start">
                      <DropdownMenuItem onSelect={() => column.toggleSorting(false)}><ArrowUp /> Sort ascending</DropdownMenuItem>
                      <DropdownMenuItem onSelect={() => column.toggleSorting(true)}><ArrowDown /> Sort descending</DropdownMenuItem>
                      <DropdownMenuSeparator />
                      <DropdownMenuItem onSelect={() => toggleGroup(column)}><Group /> {column.getIsGrouped() ? 'Stop grouping' : 'Group by this column'}</DropdownMenuItem>
                      <DropdownMenuItem onSelect={() => freezeUpTo(column.id)}><Pin /> Freeze up to here</DropdownMenuItem>
                      {layout.columnPinning.start.length > 0 && (
                        <DropdownMenuItem onSelect={() => change('columnPinning')({ start: [], end: [] })}><PinOff /> Unfreeze columns</DropdownMenuItem>
                      )}
                      <DropdownMenuSeparator />
                      <DropdownMenuItem onSelect={() => column.toggleVisibility(false)}><EyeOff /> Hide column</DropdownMenuItem>
                    </DropdownMenuContent>
                  </DropdownMenu>
                  <div aria-hidden onMouseDown={header.getResizeHandler()} onTouchStart={header.getResizeHandler()}
                    className="absolute inset-y-0 -right-1 z-10 w-2 cursor-col-resize touch-none select-none hover:bg-primary/50" />
                </div>
              )
            })}
          </div>
          {filterRow && (
            <div role="row" className="flex border-b bg-secondary">
              {visible.map((column) => (
                <div key={column.id} role="cell" style={cellStyle(column)} className="shrink-0 border-r bg-secondary p-1">
                  <Input aria-label={`Filter ${info.get(column.id)!.title}`} className="h-6 bg-card px-1.5 text-xs md:text-xs"
                    placeholder={info.get(column.id)!.type === 'number' ? 'e.g. >100' : undefined}
                    value={String(filters.find((filter) => filter.id === column.id)?.value ?? '')}
                    onChange={({ target }) => setFilters((old) => [...old.filter((filter) => filter.id !== column.id), ...(target.value ? [{ id: column.id, value: target.value }] : [])])} />
                </div>
              ))}
            </div>
          )}
        </div>

        <div role="rowgroup" className="relative" style={{ height: virtualizer.getTotalSize(), width }}>
          {virtualizer.getVirtualItems().map((item) => {
            const row = rows[item.index], isGroup = row.getIsGrouped()
            return (
              <div key={row.id} role="row" aria-rowindex={item.index + 1} style={{ transform: `translateY(${item.start}px)`, height: rowHeight }}
                className="group/row absolute top-0 left-0 flex">
                {row.getVisibleCells().map((cell) => {
                  const { column } = cell, about = info.get(column.id)!
                  const own = isGroup && column.id === row.groupingColumnId
                  const text = !isGroup ? display(cell.getValue<Value>(), about, result.periodicity)
                    : own ? display(row.groupingValue as Value, about, result.periodicity) || '(blank)'
                    : about.total ? totals.format(cell.getValue<number>()) : ''
                  return (
                    <div key={cell.id} role="cell" style={cellStyle(column)} title={text}
                      className={cn('shrink-0 truncate border-r border-b px-2 leading-[29px] group-hover/row:bg-accent', isGroup ? 'bg-muted font-medium' : 'bg-card',
                        about.type === 'number' && 'text-right tabular-nums')}>
                      {own ? (
                        <button type="button" aria-expanded={row.getIsExpanded()} onClick={row.getToggleExpandedHandler()} className="inline-flex max-w-full items-center gap-1">
                          <ChevronRight className={cn('size-3.5 shrink-0 transition-transform', row.getIsExpanded() && 'rotate-90')} />
                          <span className="truncate">{text} ({totals.format(leaves(row.subRows).length)})</span>
                        </button>
                      ) : text}
                    </div>
                  )
                })}
              </div>
            )
          })}
          {rows.length === 0 && <p className="sticky left-0 w-fit p-6 text-muted-foreground">{result.rows.length === 0 ? 'There is no data for these filters.' : 'No row matches the filters.'}</p>}
        </div>

        {sums.size > 0 && rows.length > 0 && (
          <div role="rowgroup" className="sticky bottom-0 z-10" style={{ width }}>
            <div role="row" className="flex border-t-2 bg-secondary font-semibold">
              {visible.map((column, index) => {
                const text = sums.has(column.id) ? totals.format(sums.get(column.id)!) : index === 0 ? 'Total' : ''
                return (
                  <div key={column.id} role="cell" style={cellStyle(column)} title={text}
                    className={cn('shrink-0 truncate border-r bg-secondary px-2 py-1.5', sums.has(column.id) && 'text-right tabular-nums')}>{text}</div>
                )
              })}
            </div>
          </div>
        )}
      </div>
    </div>
  )
}
