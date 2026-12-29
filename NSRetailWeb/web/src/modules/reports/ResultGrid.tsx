import {
  columnFilteringFeature, columnGroupingFeature, columnOrderingFeature, columnPinningFeature, columnResizingFeature,
  columnSizingFeature, columnVisibilityFeature, constructAggregationFn, createExpandedRowModel, createFilteredRowModel,
  createGroupedRowModel, createSortedRowModel, globalFilteringFeature, rowAggregationFeature, rowExpandingFeature,
  rowSortingFeature, tableFeatures, useTable, type Column, type ColumnDef, type FilterFn, type Row, type SortFn, type Updater,
} from '@tanstack/react-table'
import { useVirtualizer } from '@tanstack/react-virtual'
import {
  ArrowDown, ArrowUp, ChevronRight, Columns3, Download, EyeOff, Filter, Group, ListRestart, MoreVertical, Pin, PinOff, Save, SearchX, X,
} from 'lucide-react'
import { useDeferredValue, useEffect, useMemo, useRef, useState, type CSSProperties, type ReactNode } from 'react'
import { useSession } from '@/app/session'
import { Panel } from '@/components/Panel'
import { SearchField } from '@/components/SearchField'
import { ErrorText, StatusBadge } from '@/components/States'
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

const rowHeight = 36
/** On a phone the tools of a list show only their icon. */
const tool = 'max-md:size-9 max-md:px-0'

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

/** The state of a user or a dealer, as the lists give it. */
const isActive = (text: string) => /^(in-?)?active$/i.test(text)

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
  column.name === 'ITEMNAME' ? 300 : Math.min(280, Math.max(column.type === 'number' ? 112 : 128, column.title.length * 8 + 54))

interface Props {
  reportId: string
  title: string
  result: ReportResult
  seconds?: number
  /** Where Excel export is asked for. Lists outside the reports have their own address. */
  exportPath?: string
  /** Buttons in front of every row, for lists that can be edited. */
  actions?: { width: number; render: (row: ReportRow) => ReactNode; header?: (filtered: ReportRow[]) => ReactNode }
  isSelected?: (row: ReportRow) => boolean
  /** For the lists outside the reports: their filter and buttons, which stand with the find field above the panel. */
  toolbar?: ReactNode
  /** While a record is edited beside the list, it shows only these columns, and a click on a row picks that record. */
  narrow?: { columns: string[]; onPick: (row: ReportRow) => void }
  /** The editor beside the list. */
  aside?: ReactNode
}

export function ResultGrid({ reportId, title, result, seconds, exportPath = '/reports/results', actions: buttons, isSelected, toolbar, narrow, aside }: Props) {
  const actions = narrow ? undefined : buttons
  const isList = toolbar !== undefined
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
    state: {
      ...layout, columnFilters: deferredFilters, globalFilter,
      ...(narrow && {
        columnVisibility: Object.fromEntries(result.columns.map(({ name }) => [name, narrow.columns.includes(name)])), columnOrder: narrow.columns, grouping: [], columnPinning: { start: [], end: [] }, columnSizing: {},
      }),
    },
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
  const lead = actions?.width ?? 0
  const leadStyle: CSSProperties = { width: lead, position: 'sticky', insetInlineStart: 0, zIndex: 2 }
  const width = narrow ? '100%' : table.getTotalSize() + lead
  const sums = useMemo(() => new Map(result.columns.map((column, index) => [column.name, index] as const)
    .filter(([name]) => info.get(name)!.total)
    .map(([name, index]) => [name, add(filteredRows.map((row) => row.original[index]))])), [filteredRows, result, info])

  const virtualizer = useVirtualizer({
    count: rows.length,
    getScrollElement: () => scroller.current,
    estimateSize: () => rowHeight,
    overscan: 12,
  })

  // The picked record stays in view when the list becomes narrow.
  const selectedIndex = isSelected ? rows.findIndex((row) => !row.getIsGrouped() && isSelected(row.original)) : -1
  const isNarrow = narrow !== undefined
  useEffect(() => {
    if (isNarrow && selectedIndex >= 0) virtualizer.scrollToIndex(selectedIndex, { align: 'auto' })
  }, [isNarrow, selectedIndex, virtualizer])

  useEffect(() => {
    if (!message || message.error) return
    const timer = setTimeout(() => setMessage(undefined), 4000)
    return () => clearTimeout(timer)
  }, [message])

  const cellStyle = (column: GridColumn): CSSProperties => {
    if (narrow) return { flex: '1 1 0', minWidth: 0 }
    const pinned = column.getIsPinned() === 'start'
    return { width: column.getSize(), ...(pinned && { position: 'sticky', insetInlineStart: column.getStart('start') + lead, zIndex: 1 }) }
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
      const response = await post(`${exportPath}/${result.resultId}/excel`, {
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

  const tools = (
      <>
        {!isList && <h2 className="mr-1 type-card max-md:hidden">Results</h2>}
        <SearchField label={isList ? `Find in ${title.toLowerCase()}` : 'Find in results'} className="w-60 max-sm:w-full" value={search} onChange={(event) => setSearch(event.target.value)} />
        {toolbar}
        {narrow ? <span role="status" className="ml-auto text-muted-foreground tabular-nums">Record count : {count}</span> : <>
        <Button variant="outline" size="sm" className={tool} title="Column filters" aria-pressed={filterRow}
          onClick={() => { setFilterRow(!filterRow); if (filterRow) setFilters([]) }}><Filter /> <span className="max-md:sr-only">Column filters</span></Button>
        <Popover>
          <PopoverTrigger asChild><Button variant="outline" size="sm" className={tool} title="Columns"><Columns3 /> <span className="max-md:sr-only">Columns</span></Button></PopoverTrigger>
          <PopoverContent align="start" className="max-h-96 w-72 overflow-y-auto p-2">
            {result.columns.filter((column) => !column.name.endsWith('ID')).map((column) => (
              <label key={column.name} className="flex items-center gap-2 rounded-sm px-2 py-1.5 hover:bg-accent">
                <Checkbox checked={layout.columnVisibility[column.name] !== false}
                  onCheckedChange={(on) => change('columnVisibility')((old) => ({ ...old, [column.name]: on === true }))} />
                {column.title}
              </label>
            ))}
          </PopoverContent>
        </Popover>
        {layout.grouping.map((name) => (
          <span key={name} className="flex h-9 items-center gap-1 rounded-md bg-selected pr-1.5 pl-3 font-medium text-selected-foreground">
            Grouped by {info.get(name)?.title}
            <Button variant="ghost" size="icon-xs" aria-label={`Remove group ${info.get(name)?.title}`}
              onClick={() => change('grouping')((old) => old.filter((other) => other !== name))}><X /></Button>
          </span>
        ))}
        <div className="ml-auto flex flex-wrap items-center gap-2">
          {message?.error && <ErrorText>{message.text}</ErrorText>}
          <span role="status" className="text-muted-foreground tabular-nums">{message && !message.error ? message.text : <><span className="max-sm:sr-only">Record count : </span>{`${count}${seconds === undefined ? '' : `, ${seconds.toFixed(1)} s`}`}</>}</span>
          <Button variant="outline" size="sm" className={tool} title="Save layout" onClick={() => { saveLayout(user, reportId, layout); setMessage({ text: 'Layout saved.' }) }}><Save /> <span className="max-md:sr-only">Save layout</span></Button>
          <Button variant="outline" size="icon-sm" className={tool} aria-label="Reset layout" title="Reset layout"
            onClick={() => { removeLayout(user, reportId); setLayout(defaultLayout(result.columns)); setMessage({ text: 'Layout reset.' }) }}><ListRestart /></Button>
          <Button variant="outline" size="sm" className={tool} title="Export to Excel" onClick={exportExcel} busy={exporting} disabled={filteredRows.length === 0}>
            <Download /> <span className="max-md:sr-only">Excel</span>
          </Button>
        </div>
        </>}
      </>
  )

  return (
    <div className="flex h-full flex-col px-4 pb-4 md:px-6 md:pb-6">
      {isList && <div className="mb-4 flex flex-wrap items-center gap-3">{tools}</div>}
      <div className="relative flex min-h-0 flex-1 gap-4">
    <Panel className="flex h-full min-w-0 flex-1 flex-col">
      {!isList && <div className="flex min-h-12 flex-wrap items-center gap-2 border-b px-3 py-1.5">{tools}</div>}

      <div ref={scroller} role="table" aria-label={title} aria-rowcount={rows.length} className="min-h-0 flex-1 overflow-auto bg-card">
        <div role="rowgroup" className="sticky top-0 z-10" style={{ width }}>
          <div role="row" className="flex min-h-9 border-b bg-secondary type-label">
            {actions && <div role="columnheader" aria-label="Actions" style={leadStyle} className="flex shrink-0 items-center border-r bg-secondary px-1">{actions.header?.(filteredRows.map((row) => row.original))}</div>}
            {table.getHeaderGroups()[0].headers.map((header) => {
              const { column } = header, about = info.get(column.id)!, sorted = column.getIsSorted()
              return (
                <div key={header.id} role="columnheader" aria-sort={sorted === 'asc' ? 'ascending' : sorted === 'desc' ? 'descending' : 'none'}
                  style={cellStyle(column)} className={cn('group relative flex shrink-0 items-stretch border-r bg-secondary', dragged === column.id && 'opacity-50')}
                  onDragOver={(event) => { if (dragged && dragged !== column.id) event.preventDefault() }}
                  onDrop={() => { if (dragged) moveColumn(dragged, column.id); setDragged(undefined) }}>
                  <button type="button" draggable={!narrow} onDragStart={() => setDragged(column.id)} onDragEnd={() => setDragged(undefined)}
                    onClick={column.getToggleSortingHandler()} title={about.title}
                    className={cn('focus-inset flex min-w-0 flex-1 items-center gap-1 py-2 pl-3 text-left', about.type === 'number' && 'justify-end text-right')}>
                    <span className="line-clamp-2">{about.title}</span>
                    {sorted && (sorted === 'asc' ? <ArrowUp className="size-3.5 shrink-0" /> : <ArrowDown className="size-3.5 shrink-0" />)}
                  </button>
                  {!narrow && <>
                  <DropdownMenu>
                    <DropdownMenuTrigger aria-label={`Options for ${about.title}`}
                      className="focus-inset w-5 shrink-0 rounded-sm opacity-0 group-hover:opacity-100 focus-visible:opacity-100 data-[state=open]:opacity-100">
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
                  </>}
                </div>
              )
            })}
          </div>
          {filterRow && (
            <div role="row" className="flex border-b bg-secondary">
              {actions && <div role="cell" style={leadStyle} className="shrink-0 border-r bg-secondary" />}
              {visible.map((column) => (
                <div key={column.id} role="cell" style={cellStyle(column)} className="shrink-0 border-r bg-secondary p-1">
                  <Input aria-label={`Filter ${info.get(column.id)!.title}`} className="focus-inset h-7 rounded-sm px-2 text-xs max-md:h-7 md:text-xs"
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
            const row = rows[item.index], isGroup = row.getIsGrouped(), selected = !isGroup && isSelected?.(row.original) === true
            return (
              <div key={row.id} role="row" aria-rowindex={item.index + 1} style={{ transform: `translateY(${item.start}px)`, height: rowHeight }}
                aria-current={selected || undefined} onClick={narrow && (() => narrow.onPick(row.original))}
                className={cn('absolute top-0 left-0 flex bg-(--row)', selected ? 'text-selected-foreground [--row:var(--selected)] hover:[--row:var(--selected-hover)]'
                  : cn('hover:[--row:var(--accent)]', isGroup ? '[--row:var(--muted)]' : '[--row:var(--card)]'), narrow && 'w-full cursor-pointer')}>
                {actions && (
                  <div role="cell" style={leadStyle} className="flex shrink-0 items-center border-r border-b bg-(--row) px-1">
                    {!isGroup && actions.render(row.original)}
                  </div>
                )}
                {row.getVisibleCells().map((cell) => {
                  const { column } = cell, about = info.get(column.id)!
                  const own = isGroup && column.id === row.groupingColumnId
                  const text = !isGroup ? display(cell.getValue<Value>(), about, result.periodicity)
                    : own ? display(row.groupingValue as Value, about, result.periodicity) || '(blank)'
                    : about.total ? totals.format(cell.getValue<number>()) : ''
                  return (
                    <div key={cell.id} role="cell" style={cellStyle(column)} title={text}
                      className={cn('shrink-0 truncate border-b bg-(--row) px-3 leading-[35px]', isGroup && 'font-medium',
                        about.type === 'number' && 'text-right tabular-nums', column.getIsPinned() && 'border-r')}>
                      {own ? (
                        <button type="button" aria-expanded={row.getIsExpanded()} onClick={row.getToggleExpandedHandler()} className="focus-inset inline-flex max-w-full items-center gap-1">
                          <ChevronRight className={cn('size-3.5 shrink-0 transition-transform', row.getIsExpanded() && 'rotate-90')} />
                          <span className="truncate">{text} ({totals.format(leaves(row.subRows).length)})</span>
                        </button>
                      ) : isActive(text) ? <StatusBadge tone={text.toLowerCase() === 'active' ? 'success' : 'neutral'}>{text}</StatusBadge>
                        : narrow && column.id === narrow.columns[0] ? <button type="button" className={cn('focus-inset block w-full truncate text-left', selected ? 'font-bold' : 'font-medium')}>{text}</button> : text}
                    </div>
                  )
                })}
              </div>
            )
          })}
          {rows.length === 0 && <p className="sticky left-0 flex w-fit items-center gap-2 p-6 text-muted-foreground"><SearchX className="size-4" aria-hidden /> {result.rows.length === 0 ? 'There is no data for these filters.' : 'No row matches the filters.'}</p>}
        </div>

        {sums.size > 0 && rows.length > 0 && (
          <div role="rowgroup" className="sticky bottom-0 z-10" style={{ width }}>
            <div role="row" className="flex min-h-10 items-center border-t bg-secondary font-bold">
              {actions && <div role="cell" style={leadStyle} className="h-10 shrink-0 border-r bg-secondary" />}
              {visible.map((column, index) => {
                const text = sums.has(column.id) ? totals.format(sums.get(column.id)!) : index === 0 ? 'Total' : ''
                return (
                  <div key={column.id} role="cell" style={cellStyle(column)} title={text}
                    className={cn('shrink-0 truncate bg-secondary px-3 py-2.5', sums.has(column.id) && 'text-right tabular-nums')}>{text}</div>
                )
              })}
            </div>
          </div>
        )}
      </div>
    </Panel>
        {aside}
      </div>
    </div>
  )
}
