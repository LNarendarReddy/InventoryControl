import { ArrowDown, ArrowUp, CheckCircle2, Clock, PackagePlus } from 'lucide-react'
import { useContext, useMemo, useState, type ReactNode } from 'react'
import { messageOf } from '@/lib/api'
import { cn } from '@/lib/utils'
import type { ReportInput } from '@/modules/reports/types'
import { Donut, TimeChart, type Point, type Slice } from './charts'
import { itemCounts, useBranches, useGroups, useItems, useToday, type Branch, type Cost, type Day, type Groups, type Place, type Range, type Summary } from './data'
import { ExpandButton, ExpansionContext, useExpanded, useSection } from './expand'
import { clock, count, fullDate, monthName, percent, rupees, shortDate, shortRupees } from './format'
import { branchRegister, salesReport, warehouseRegister } from './open-report'
import { Card, Legend, Progress, Total, useTip } from './parts'

interface Props {
  summary: Summary
  range: Range
  cost: Cost
  busy: boolean
  firstDate: string
  /** The selected branch. Without it the figures cover the whole company. */
  place?: Place
  open: (reportId: string, input: Partial<ReportInput>) => void
}

const purchases = { name: 'Purchases', color: 'var(--series-1)' }
const received = { name: 'Received', color: 'var(--series-1)' }
const soldAtCost = { name: 'Cost of goods sold', color: 'var(--series-2)' }
const costNote = (cost: Cost) => `At ${cost === 'Avg' ? 'average' : 'latest'} cost price, without tax`
const sum = <T,>(rows: T[], value: (row: T) => number) => rows.reduce((total, row) => total + value(row), 0)
const byBranch = ['IncludeDate', 'IncludeBranch']
/** Company sales are those of the branches and of the warehouse itself. */
const salesOf = ({ days, branches }: Summary) => {
  const total = sum(days, (day) => (day.previous ? 0 : day.saleValue)), stores = sum(branches, (branch) => branch.saleValue)
  return { total, stores, warehouse: total - stores }
}
const scope = (place?: Place) => place?.name ?? 'Whole company'
const only = (place?: Place): Partial<ReportInput> => (place ? { branches: [place.id] } : {})

const purchase = (day: Day, cost: Cost) => day[`purchase${cost}Cost`]
const dispatch = (day: Day, cost: Cost) => day[`dispatch${cost}Cost`]
const branchPurchase = (day: Day, cost: Cost) => day[`branchPurchase${cost}Cost`]
const sale = (row: Day | Branch, cost: Cost) => row[`sale${cost}Cost`]
const inward = (branch: Branch, cost: Cost) => branch[`inward${cost}Cost`]
/** Stock received in a day: dispatches accepted and purchases received directly. */
const receivedOn = (day: Day, cost: Cost) => purchase(day, cost) + dispatch(day, cost)

/** Days, or weeks and months when there are too many days to read. */
function group(days: Day[], values: (days: Day[]) => number[]): { points: Point[]; unit: 'day' | 'week' | 'month' } {
  const rows = days.filter((day) => !day.previous)
  const unit = rows.length <= 45 ? 'day' : rows.length <= 185 ? 'week' : 'month'
  const groups = new Map<string, Day[]>()
  rows.forEach((day, i) => {
    const key = unit === 'month' ? day.summaryDate.slice(0, 7) : unit === 'week' ? String(Math.floor(i / 7)) : day.summaryDate.slice(0, 10)
    const list = groups.get(key)
    if (list) list.push(day)
    else groups.set(key, [day])
  })
  return {
    unit,
    points: [...groups].map(([key, list]) => {
      const from = list[0].summaryDate, to = list[list.length - 1].summaryDate
      return {
        key,
        label: unit === 'month' ? monthName(from) : shortDate(from),
        title: from === to ? fullDate(from) : `${fullDate(from)} to ${fullDate(to)}`,
        values: values(list),
      }
    }),
  }
}

export function TodaySales({ place }: { place?: Place }) {
  const today = useToday()
  const data = useMemo(() => {
    if (!today.data) return undefined
    const mine = <T extends { branchId: number }>(rows: T[]) => (place ? rows.filter((row) => row.branchId === place.id) : rows)
    const payments = new Map<string, number>()
    mine(today.data.payments).forEach(({ mopName, mopValue }) => payments.set(mopName, (payments.get(mopName) ?? 0) + mopValue))
    return {
      readAt: today.data.readAt, branches: mine(today.data.branches), payments: [...payments].sort((a, b) => b[1] - a[1]),
      refunds: new Map(mine(today.data.refunds).map((refund) => [refund.branchId, refund])),
    }
  }, [today.data, place])
  const value = sum(data?.branches ?? [], (branch) => branch.saleValue)
  const tax = sum(data?.branches ?? [], (branch) => branch.taxValue)
  const bills = sum(data?.branches ?? [], (branch) => branch.billCount)
  const refunds = [...data?.refunds.values() ?? []]
  const refundValue = sum(refunds, (refund) => refund.refundValue), refundCount = sum(refunds, (refund) => refund.refundCount)
  const { expanded, hidden } = useSection('today')
  return (
    <section className={cn('rounded-xl border bg-card px-4 py-3 xl:col-span-2', hidden && 'hidden', expanded && 'expanded flex min-h-0 flex-1 flex-col')}>
      <div className="flex flex-wrap items-center gap-x-8 gap-y-3">
        <div>
          <h2 className="text-xs text-muted-foreground">Today's running sales{place && `, ${place.name}`}</h2>
          {data ? (
            <p className="text-2xl font-semibold" title={rupees(value)}>
              {shortRupees(value)} <span className="text-xs font-normal text-muted-foreground">total bill amount, with tax</span>
            </p>
          ) : !today.isError && <div className="mt-3 w-64"><Progress label="Loading today's running sales" /></div>}
        </div>
        {data && (bills > 0 || refundCount > 0) && (
          <>
            <Small label="Net amount, without tax" value={shortRupees(value - tax)} title={rupees(value - tax)} />
            <Small label="Tax" value={shortRupees(tax)} title={rupees(tax)} />
            <Small label={`Customer refunds (${count(refundCount)})`} value={shortRupees(refundValue)} title={rupees(refundValue)} />
          </>
        )}
        {today.isError ? <p className="text-destructive">{messageOf(today.error)}</p> : data && (bills === 0 ? (
          <p className="text-muted-foreground">No bills received from {place ? place.name : 'the branches'} yet today.</p>
        ) : (
          <>
            <Small label="Bills" value={count(bills)} />
            <Small label="Average bill" value={rupees(value / bills)} />
            {!place && <Small label="Branches billing" value={count(data.branches.length)} />}
            <div className="flex flex-wrap gap-x-6 gap-y-2 border-l pl-6">
              {data.payments.map(([name, paid]) => <Small key={name} label={name} value={shortRupees(paid)} title={rupees(paid)} />)}
            </div>
          </>
        ))}
        {data && <p className="ml-auto text-xs text-muted-foreground">Read at {clock(data.readAt)}. Updates every 5 minutes.</p>}
        <ExpandButton id="today" title="Today's running sales" />
      </div>
      {expanded && data && bills > 0 && (
        <div className="mt-4 min-h-0 flex-1 overflow-auto">
          <table className="w-full text-xs tabular-nums">
            <thead className="sticky top-0 bg-card text-muted-foreground">
              <tr>
                <th className="pb-1.5 text-left font-medium">Branch</th><th className="pb-1.5 text-right font-medium">Bill amount</th>
                <th className="pb-1.5 text-right font-medium">Tax</th><th className="pb-1.5 text-right font-medium">Net amount</th>
                <th className="pb-1.5 text-right font-medium">Customer refunds</th>
                <th className="pb-1.5 text-right font-medium">Bills</th><th className="pb-1.5 text-right font-medium">Average bill</th>
                <th className="pb-1.5 text-right font-medium">Last bill</th>
              </tr>
            </thead>
            <tbody>
              {data.branches.map((branch) => (
                <tr key={branch.branchId} className="border-t">
                  <td className="py-1">{branch.branchName}</td>
                  <td className="py-1 text-right font-medium">{rupees(branch.saleValue)}</td>
                  <td className="py-1 text-right">{rupees(branch.taxValue)}</td>
                  <td className="py-1 text-right">{rupees(branch.saleValue - branch.taxValue)}</td>
                  <td className="py-1 text-right">{rupees(data.refunds.get(branch.branchId)?.refundValue ?? 0)}</td>
                  <td className="py-1 text-right">{count(branch.billCount)}</td>
                  <td className="py-1 text-right">{rupees(branch.saleValue / (branch.billCount || 1))}</td>
                  <td className="py-1 text-right">{clock(branch.lastBill)}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
    </section>
  )
}

const Small = ({ label, value, title }: { label: string; value: string; title?: string }) => (
  <div title={title}><p className="text-xs text-muted-foreground">{label}</p><p className="font-semibold">{value}</p></div>
)

export function Figures({ summary, range, cost, busy, firstDate, place }: Props) {
  const now = summary.days.filter((day) => !day.previous), before = summary.days.filter((day) => day.previous)
  const days = Math.round((Date.parse(range.to) - Date.parse(range.from)) / 86400000) + 1
  // Without every day of the previous period the comparison would mislead.
  const comparable = Date.parse(range.from) - days * 86400000 >= Date.parse(firstDate)
  const bills = (rows: Day[]) => sum(rows, (day) => day.billCount)
  const value = (rows: Day[]) => sum(rows, (day) => day.saleValue)
  const { stores, warehouse } = salesOf(summary)
  const { id: open } = useContext(ExpansionContext)
  const cards: Figure[] = [
    { id: 'total-sales', label: 'Total sales', of: value, format: shortRupees, upIsGood: true },
    { id: 'total-purchases', label: 'Purchases at cost', of: (rows) => sum(rows, (day) => purchase(day, cost)), note: costNote(cost), format: shortRupees },
    { id: 'total-dispatches', label: place ? 'Stock received at cost' : 'Stock received by branches at cost', of: (rows) => sum(rows, (day) => dispatch(day, cost) + branchPurchase(day, cost)), note: `Dispatches accepted and stock entry at branches. ${costNote(cost)}`, format: shortRupees },
    { id: 'total-bills', label: 'Bills', of: bills, format: count, upIsGood: true },
    { id: 'average-bill', label: 'Average bill value', of: (rows) => value(rows) / (bills(rows) || 1), format: rupees, upIsGood: true },
  ]
  return (
    <div className={cn('grid grid-cols-2 gap-4 md:grid-cols-3 lg:grid-cols-5 xl:col-span-2', open && (cards.some(({ id }) => id === open) ? 'flex min-h-0 flex-1 flex-col' : 'hidden'))}>
      {cards.map((card) => {
        const current = card.of(now), earlier = card.of(before)
        const change = comparable && earlier > 0 ? current / earlier - 1 : undefined
        const Arrow = (change ?? 0) < 0 ? ArrowDown : ArrowUp
        const figures = (
          <>
            <p className="text-xl font-semibold">{card.format(current)}</p>
            <p className="mt-0.5 flex items-center gap-1 text-xs text-muted-foreground">
              {change === undefined ? 'No earlier period to compare' : (
                <>
                  <span className="flex items-center gap-0.5 font-medium"
                    style={{ color: card.upIsGood ? `var(--${change < 0 ? 'bad' : 'good'})` : 'var(--foreground)' }}>
                    <Arrow className="size-3" aria-label={change < 0 ? 'Down' : 'Up'} />{percent(Math.abs(change))}
                  </span>
                  from the previous {days} days
                </>
              )}
            </p>
            {card.id === 'total-sales' && !place && warehouse >= 1 && (
              <p className="mt-0.5 text-xs text-muted-foreground">Branches {shortRupees(stores)} + Warehouse {shortRupees(warehouse)}</p>
            )}
            {card.id === 'total-dispatches' && (
              <p className="mt-0.5 text-xs text-muted-foreground">
                Dispatches {shortRupees(sum(now, (day) => dispatch(day, cost)))} + Stock entry {shortRupees(sum(now, (day) => branchPurchase(day, cost)))}
              </p>
            )}
          </>
        )
        if (card.id === open) return <FigureTrend key={card.id} card={card} days={summary.days} place={place} busy={busy}>{figures}</FigureTrend>
        return (
          <section key={card.id} className={cn('relative rounded-xl border bg-card px-4 py-3', open && 'hidden')}>
            <h2 className="pr-6 text-xs text-muted-foreground">{card.label}</h2>
            {busy && <div className="absolute inset-x-4 top-12"><Progress label={`Loading ${card.label}`} /></div>}
            <div aria-busy={busy} className={cn(busy && 'stale')}>{figures}</div>
            <div className="absolute top-1.5 right-1.5"><ExpandButton id={card.id} title={card.label} /></div>
          </section>
        )
      })}
    </div>
  )
}

interface Figure {
  id: string
  label: string
  of: (days: Day[]) => number
  format: (value: number) => string
  note?: string
  upIsGood?: boolean
}

/** An expanded figure shows how it moved over the period. */
function FigureTrend({ card, days, place, busy, children }: { card: Figure; days: Day[]; place?: Place; busy: boolean; children: ReactNode }) {
  const { points, unit } = group(days, (rows) => [card.of(rows)])
  const exact = card.format === shortRupees ? rupees : card.format
  return (
    <Card id={card.id} title={card.label} busy={busy} note={`${scope(place)}, by ${unit}.${card.note ? ` ${card.note}` : ''}`}
      table={{ head: ['Date', card.label], rows: points.map((point) => [point.title, exact(point.values[0])]),
        foot: [card.id === 'average-bill' ? 'Average' : 'Total', exact(card.of(days.filter((day) => !day.previous)))] }}>
      <div className="mb-4">{children}</div>
      <TimeChart kind="columns" points={points} series={[{ name: card.label, color: 'var(--series-1)' }]} label={`${card.label} over time`}
        format={exact} axis={card.format === count ? count : undefined} />
    </Card>
  )
}

export function PurchaseVersusSales({ summary, cost, busy, place }: Props) {
  const { points, unit } = useMemo(
    () => group(summary.days, (days) => [sum(days, (day) => purchase(day, cost)), sum(days, (day) => sale(day, cost))]), [summary, cost])
  const bought = sum(points, (point) => point.values[0]), sold = sum(points, (point) => point.values[1])
  return (
    <Card id="purchases-sales" title="Purchases and cost of goods sold" note={`${scope(place)}, by ${unit}. ${costNote(cost)}.${place && !place.isWarehouse ? ' Purchases are those received directly from suppliers.' : ''}`} busy={busy}
      table={{ head: ['Date', purchases.name, soldAtCost.name], rows: points.map((point) => [point.title, ...point.values.map(rupees)]), foot: ['Total', rupees(bought), rupees(sold)] }}>
      <div className="mb-2 flex flex-wrap items-center justify-between gap-2">
        <p>
          Purchased <strong>{shortRupees(bought)}</strong>, cost of goods sold <strong>{shortRupees(sold)}</strong>, both without tax.{' '}
          <span className="text-muted-foreground">{shortRupees(Math.abs(bought - sold))} {bought >= sold ? 'more purchased than sold' : 'more sold than purchased'}</span>
        </p>
        <Legend items={[purchases, soldAtCost]} />
      </div>
      <TimeChart kind="columns" points={points} series={[purchases, soldAtCost]} label="Purchases and cost of goods sold" format={rupees} />
    </Card>
  )
}

export function DailySales({ summary, busy, open, place }: Props) {
  const { points, unit } = useMemo(
    () => group(summary.days, (days) => [sum(days, (day) => day.saleValue), sum(days, (day) => day.billCount)]), [summary])
  const line = useMemo(() => points.map((point) => ({ ...point, values: point.values.slice(0, 1) })), [points])
  const total = sum(points, (point) => point.values[0])
  const best = points.reduce<Point | undefined>((top, point) => (!top || point.values[0] > top.values[0] ? point : top), undefined)
  return (
    <Card id="sales-by-day" title={`Sales by ${unit}`} note={`${scope(place)}, total sale value with tax.${unit === 'day' ? ' Click a day to open its Sales report.' : ''}`} busy={busy}
      table={{ head: ['Date', 'Sales', 'Bills'], rows: points.map((point) => [point.title, rupees(point.values[0]), count(point.values[1])]),
        foot: ['Total', rupees(total), count(sum(points, (point) => point.values[1]))] }}>
      <p className="mb-2">Total: <strong>{shortRupees(total)}</strong>{best && <><span className="text-muted-foreground"> · </span>Highest: <strong>{shortRupees(best.values[0])}</strong> <span className="text-muted-foreground">on {best.title}</span></>}</p>
      <TimeChart kind="line" points={line} series={[{ name: 'Sales', color: 'var(--series-1)' }]} label="Sales over time" format={rupees}
        onOpen={unit === 'day' ? (point) => open(salesReport, { fromDate: point.key, toDate: point.key, includes: byBranch, ...only(place) }) : undefined} />
    </Card>
  )
}

// A darker slice sold more. The first five need white text.
const ranks = ['#1757ac', '#1b64be', '#2370cd', '#257de0', '#338ced', '#519ced', '#6aabf1', '#84b9f3', '#9dc8f7', '#b6d5f8']

const levels = [
  { name: 'Above 1.5 times the average', from: 1.5, color: 'var(--much-more)', ink: '#ffffff' },
  { name: '1.15 to 1.5 times', from: 1.15, color: 'var(--more)', ink: '#191919' },
  { name: 'Near the average', from: 0.85, color: 'var(--near)', ink: 'var(--near-ink)' },
  { name: '0.5 to 0.85 times', from: 0.5, color: 'var(--less)', ink: '#191919' },
  { name: 'Below half', from: -Infinity, color: 'var(--much-less)', ink: '#ffffff' },
]

export function BranchShare({ summary, busy, open }: Props) {
  const [active, setActive] = useState<number>()
  const { show, hide, node } = useTip()
  const expanded = useExpanded()
  const branches = useMemo(() => [...summary.branches].sort((a, b) => b.saleValue - a.saleValue), [summary])
  const { total, stores, warehouse } = salesOf(summary)
  const warehouseId = useBranches().data?.find(({ isWarehouse }) => isWarehouse)?.id ?? null
  const selling = branches.filter((branch) => branch.saleValue > 0).length
  const average = stores / (selling || 1)
  const slices: Slice[] = [
    ...branches.slice(0, 10).map((branch, i) => (
      { id: branch.branchId, name: branch.branchName, value: branch.saleValue, color: ranks[i], ink: i < 5 ? '#ffffff' : '#191919' })),
    {
      id: null, name: `Other ${Math.max(0, branches.length - 10)} branches`, value: sum(branches.slice(10), (branch) => branch.saleValue),
      color: 'var(--others)', ink: 'var(--near-ink)',
    },
    ...(warehouse >= 1 ? [{ id: warehouseId, name: 'Warehouse', mark: 'W', value: warehouse, color: 'var(--series-2)', ink: '#191919' }] : []),
  ]
  const openBranch = (id: number | null) => id !== null && open(salesReport, { branches: [id], includes: byBranch })
  return (
    <Card id="branches" title={`Sales of the ${branches.length} branches${warehouse >= 1 ? ' and the warehouse' : ''}`} note="Total sale value with tax, for the whole company. Click a branch to open its Sales report."
      busy={busy} className="xl:col-span-2">
      <div className={cn('grid gap-6', expanded ? 'lg:grid-cols-[minmax(0,24rem)_minmax(0,1fr)]' : 'lg:grid-cols-[minmax(0,30rem)_minmax(0,1fr)]')}>
        <div className="flex flex-wrap items-center justify-center gap-4 self-start">
          <Donut slices={slices} total={total} center={warehouse >= 1 ? 'with warehouse' : 'all branches'} active={active} onActive={setActive} onOpen={(slice) => openBranch(slice.id)} />
          <ol className="min-w-52 flex-1 text-xs">
            {slices.map((slice, i) => (
              <li key={`${slice.id} ${slice.name}`}>
                <button type="button" disabled={slice.id === null} onClick={() => openBranch(slice.id)}
                  onPointerEnter={() => setActive(i)} onPointerLeave={() => setActive(undefined)}
                  onFocus={() => setActive(i)} onBlur={() => setActive(undefined)}
                  className={cn('flex w-full items-center gap-2 rounded px-1.5 py-0.75 text-left outline-none focus-visible:ring-2 focus-visible:ring-ring',
                    active === i && 'bg-accent')}>
                  <span className="size-2.5 shrink-0 rounded-[3px]" style={{ background: slice.color }} />
                  <span className="min-w-0 flex-1 truncate">{i < Math.min(10, branches.length) && `${i + 1}. `}{slice.name}</span>
                  <span className="font-medium tabular-nums">{shortRupees(slice.value)}</span>
                  <span className="w-11 text-right text-muted-foreground tabular-nums">{percent(total > 0 ? slice.value / total : 0)}</span>
                </button>
              </li>
            ))}
          </ol>
        </div>
        <div className="min-w-0">
          <div className="mb-2 flex flex-wrap items-center justify-between gap-2">
            <p>
              Average for a branch: <strong>{shortRupees(average)}</strong>
              {selling < branches.length && <span className="text-muted-foreground">, without the {branches.length - selling} that had no sales</span>}
            </p>
            <Legend items={levels} />
          </div>
          <div className={cn('grid gap-1', expanded ? 'grid-cols-[repeat(auto-fill,minmax(8rem,1fr))]' : 'grid-cols-[repeat(auto-fill,minmax(7.25rem,1fr))]')}>
            {branches.map((branch, i) => {
              const level = branch.saleValue > 0 ? levels.find(({ from }) => branch.saleValue >= from * average)!
                : { color: 'transparent', ink: 'var(--muted-foreground)' }
              const title = `${i + 1}. ${branch.branchName}`
              const details = [
                { label: 'sales', value: rupees(branch.saleValue) },
                { label: 'bills', value: count(branch.billCount) },
                { label: 'of the branch average', value: percent(average > 0 ? branch.saleValue / average : 0, 0) },
              ]
              return (
                <button key={branch.branchId} type="button" onClick={() => openBranch(branch.branchId)}
                  onPointerMove={(event) => show(event, title, details)} onPointerLeave={hide}
                  onFocus={(event) => event.currentTarget.matches(':focus-visible') && show(event.currentTarget, title, details)} onBlur={hide}
                  className="rounded border border-transparent px-2 py-1 text-left text-xs outline-none hover:brightness-110 focus-visible:ring-2 focus-visible:ring-ring"
                  style={{ background: level.color, color: level.ink, borderColor: branch.saleValue > 0 ? undefined : 'var(--border)' }}>
                  <span className="block truncate">{branch.branchName}</span>
                  <span className="font-semibold">{branch.saleValue > 0 ? shortRupees(branch.saleValue) : 'No sales'}</span>
                </button>
              )
            })}
          </div>
        </div>
      </div>
      {node}
    </Card>
  )
}

type Order = 'difference' | 'sales' | 'name'

/** One line for each branch, or for each day when one branch is selected. */
export function DispatchVersusSales({ summary, cost, busy, open, place }: Props) {
  const [branchOrder, setBranchOrder] = useState<Order>('difference')
  const [dayOrder, setDayOrder] = useState<Order>('name')
  const [order, setOrder] = place ? [dayOrder, setDayOrder] : [branchOrder, setBranchOrder]
  const orders: Record<Order, string> = { difference: 'Biggest difference first', sales: 'Highest sales first', name: place ? 'Latest day first' : 'Branch name' }
  const rows = useMemo(() => {
    const list = place
      ? summary.days.filter((day) => !day.previous).map((day) => ({
        id: day.summaryDate.slice(0, 10), name: fullDate(day.summaryDate), received: receivedOn(day, cost), sold: sale(day, cost), branch: place.id,
      })).reverse()
      : summary.branches.map((branch) => ({
        id: String(branch.branchId), name: branch.branchName, received: inward(branch, cost), sold: sale(branch, cost), branch: branch.branchId,
      })).sort((a, b) => a.name.localeCompare(b.name))
    return order === 'name' ? list
      : list.sort((a, b) => order === 'sales' ? b.sold - a.sold : (b.received - b.sold) - (a.received - a.sold))
  }, [summary, cost, order, place])
  const openRegister = (row: (typeof rows)[number]) => open(place?.isWarehouse ? warehouseRegister : branchRegister,
    place ? { branches: [row.branch], periodicity: 'Daily', fromDate: row.id, toDate: row.id } : { branches: [row.branch], periodicity: 'Monthly' })
  const most = Math.max(1, ...rows.flatMap((row) => [row.received, row.sold]))
  return (
    <Card id="received-sales" title={`Stock received and sales by ${place ? 'day' : 'branch'}`} busy={busy} className="xl:row-span-2"
      note={`${place ? `${place.name}. ` : ''}Dispatches accepted and stock entry made directly, against sales. ${costNote(cost)}`}
      actions={(
        <select aria-label="Order" value={order} onChange={(event) => setOrder(event.target.value as Order)}
          className="h-7 rounded-md border border-input bg-background px-1.5 text-xs outline-none focus-visible:ring-2 focus-visible:ring-ring">
          {Object.entries(orders).map(([id, name]) => <option key={id} value={id}>{name}</option>)}
        </select>
      )}>
      <div className="mb-2 flex flex-wrap items-center justify-between gap-2">
        <p>Received <strong>{shortRupees(sum(rows, (row) => row.received))}</strong>, cost of goods sold <strong>{shortRupees(sum(rows, (row) => row.sold))}</strong>, both without tax</p>
        <Legend items={[received, soldAtCost]} />
      </div>
      <div className={cn('overflow-y-auto pr-1', useExpanded() ? 'min-h-0 flex-1' : 'h-[34rem]')}>
        <table className="w-full table-fixed text-xs tabular-nums">
          <thead className="sticky top-0 z-10 bg-card text-muted-foreground">
            <tr>
              <th className="w-[28%] pb-1.5 text-left font-medium">{place ? 'Date' : 'Branch'}</th><th aria-label="Received and sold as bars" />
              <th className="w-20 pb-1.5 text-right font-medium">Received</th><th className="w-24 pb-1.5 text-right font-medium">Cost of sold</th>
              <th className="w-24 pb-1.5 text-right font-medium">Difference</th>
            </tr>
          </thead>
          <tbody>
            {rows.map((row) => (
              <tr key={row.id} className="border-t hover:bg-accent/60">
                <td className="py-1 pr-2">
                  <button type="button" title={`Open the Stock Register of ${row.name}`} onClick={() => openRegister(row)}
                    className="block max-w-full truncate rounded text-left outline-none hover:underline focus-visible:ring-2 focus-visible:ring-ring">{row.name}</button>
                </td>
                <td className="pr-2">
                  <span className="mb-0.5 block h-1.5 rounded-r" style={{ width: `${(row.received / most) * 100}%`, background: received.color }} />
                  <span className="block h-1.5 rounded-r" style={{ width: `${(row.sold / most) * 100}%`, background: soldAtCost.color }} />
                </td>
                <td className="text-right">{shortRupees(row.received)}</td>
                <td className="text-right">{shortRupees(row.sold)}</td>
                <td className="text-right font-medium">{row.received >= row.sold ? '+' : '-'}{shortRupees(Math.abs(row.received - row.sold))}</td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </Card>
  )
}

/** A branch is listed when it received at least this much more than it sold. */
const overstocked = 1.25

export function Alerts({ summary, cost, busy }: Props) {
  const [showAll, setAll] = useState(false)
  const expanded = useExpanded()
  const all = showAll || expanded
  const pending = summary.branches.filter((branch) => branch.pendingBillCount > 0).sort((a, b) => b.pendingValue - a.pendingValue)
  const heavy = summary.branches.filter((branch) => sale(branch, cost) > 0 && inward(branch, cost) >= overstocked * sale(branch, cost))
    .sort((a, b) => (inward(b, cost) - sale(b, cost)) - (inward(a, cost) - sale(a, cost)))
  const alerts: { key: string; icon: ReactNode; title: string; text: string }[] = [
    ...pending.map((branch) => ({
      key: `closure-${branch.branchId}`, icon: <Clock className="size-4" aria-hidden />, title: `${branch.branchName}: day closure pending`,
      text: `${count(branch.pendingBillCount)} bills worth ${shortRupees(branch.pendingValue)}, since ${fullDate(branch.pendingSince!)}. Not counted in the sales figures.`,
    })),
    ...heavy.map((branch) => ({
      key: `stock-${branch.branchId}`, icon: <PackagePlus className="size-4" aria-hidden />, title: `${branch.branchName}: receiving more than it sells`,
      text: `Received ${shortRupees(inward(branch, cost))}, sold ${shortRupees(sale(branch, cost))} at cost.`,
    })),
  ]
  return (
    <Card id="attention" title="Needs attention" note="Pending day closures, and branches that received at least 25% more than they sold" busy={busy}>
      {alerts.length === 0 ? (
        <p className="flex items-center gap-2"><CheckCircle2 className="size-4" style={{ color: 'var(--good)' }} /> Nothing to show for this period.</p>
      ) : (
        <>
          <ul className={cn(!expanded && 'max-h-72 overflow-y-auto')}>
            {(all ? alerts : alerts.slice(0, 5)).map((alert) => (
              <li key={alert.key} className="flex gap-2.5 border-t py-1.5 first:border-0">
                <span className="mt-0.5" style={{ color: 'var(--warn)' }}>{alert.icon}</span>
                <span><span className="font-medium">{alert.title}</span><span className="block text-xs text-muted-foreground">{alert.text}</span></span>
              </li>
            ))}
          </ul>
          {alerts.length > 5 && !expanded && (
            <button type="button" onClick={() => setAll(!all)}
              className="mt-1.5 rounded text-xs text-primary outline-none hover:underline focus-visible:ring-2 focus-visible:ring-ring">
              {all ? 'Show fewer' : `Show all ${alerts.length}`}
            </button>
          )}
        </>
      )}
    </Card>
  )
}

interface BarRow { id: number; name: string; /** Tells rows with the same name apart. */ parent?: string | null; value: number; before: number }

function Bars({ rows, most, onOpen }: { rows: BarRow[]; most: number; onOpen: (id: number) => void }) {
  const { show, hide, node } = useTip()
  const expanded = useExpanded()
  return (
    <>
      {rows.map((row) => {
        const details = [{ label: 'sales', value: rupees(row.value) }, { label: 'in the previous period', value: rupees(row.before) }]
        return (
          <button key={row.id} type="button" onClick={() => onOpen(row.id)}
            onPointerMove={(event) => show(event, row.name, details)} onPointerLeave={hide}
            onFocus={(event) => event.currentTarget.matches(':focus-visible') && show(event.currentTarget, row.name, details)} onBlur={hide}
            className={cn('grid w-full items-center gap-2 rounded text-left text-xs outline-none hover:bg-accent focus-visible:ring-2 focus-visible:ring-ring',
              expanded ? 'grid-cols-[12rem_minmax(0,1fr)] py-1.5' : 'grid-cols-[8.5rem_minmax(0,1fr)] py-0.75')}>
            <span className="truncate">{row.name}</span>
            <span className="flex items-center gap-1.5">
              <span className="h-3 rounded-r" style={{ width: `calc((100% - 5rem) * ${Math.max(0, row.value) / most})`, background: 'var(--series-1)' }} />
              <span className="tabular-nums">{shortRupees(row.value)}</span>
            </span>
          </button>
        )
      })}
      {node}
    </>
  )
}

export function RankedBranches({ summary, busy, open }: Props) {
  const rows = useMemo(() => summary.branches
    .map((branch): BarRow => ({ id: branch.branchId, name: branch.branchName, value: branch.saleValue, before: branch.previousSaleValue }))
    .filter((row) => row.value > 0)
    .sort((a, b) => b.value - a.value), [summary])
  const most = Math.max(1, rows[0]?.value ?? 0)
  const openBranch = (id: number) => open(salesReport, { branches: [id], includes: byBranch })
  return (
    <Card id="ranked" title="Top 10 and bottom 10 branches" note="Total sale value with tax, on the same scale. Branches without sales are left out." busy={busy}>
      <div className="grid gap-x-6 gap-y-3 md:grid-cols-2">
        <div><h3 className="mb-1 text-xs font-medium">Top 10</h3><Bars rows={rows.slice(0, 10)} most={most} onOpen={openBranch} /></div>
        <div><h3 className="mb-1 text-xs font-medium">Bottom 10, lowest first</h3><Bars rows={rows.slice(-10).reverse()} most={most} onOpen={openBranch} /></div>
      </div>
    </Card>
  )
}

export function Categories({ summary, busy, open, place }: Props) {
  const rows = summary.categories.filter((category) => category.saleValue > 0)
    .map((category): BarRow => ({ id: category.categoryId, name: category.categoryName, value: category.saleValue, before: category.previousSaleValue }))
  const total = sum(summary.categories, (category) => category.saleValue)
  return (
    <Card id="categories" title="Sales by category" note={`${scope(place)}, total sale value with tax. Click a category to open its Sales report.`} busy={busy}>
      <Bars rows={rows} most={Math.max(1, rows[0]?.value ?? 0)}
        onOpen={(id) => open(salesReport, { categories: [id], includes: ['IncludeDate', 'IncludeCategory'], ...only(place) })} />
      <Total value={shortRupees(total)} />
    </Card>
  )
}

const groupSections: { id: string; title: string; name: string; from: keyof Groups }[] = [
  { id: 'classifications', title: 'Sales by classification', name: 'Classification', from: 'classifications' },
  { id: 'sub-classifications', title: 'Sales by sub classification', name: 'Sub classification', from: 'subClassifications' },
  { id: 'brands', title: 'Sales by brand', name: 'Brand', from: 'brands' },
  { id: 'manufacturers', title: 'Sales by manufacturer', name: 'Manufacturer', from: 'manufacturers' },
]

/** Four sections that are read together. */
export function SalesGroups({ range, place }: { range: Range; place?: Place }) {
  const groups = useGroups(range, place?.id)
  return groupSections.map(({ id, title, name, from }) => {
    const rows = groups.data?.[from]
    const total = rows && sum(rows, (row) => row.saleValue)
    return (
      <Card key={id} id={id} title={title} busy={groups.isPlaceholderData}
        note={`${scope(place)}, total sale value with tax${rows ? `. ${count(rows.length)} with sales` : ''}`}
        table={rows && {
          head: [name, 'Sales', 'Share'], foot: ['Total', rupees(total!), percent(total ? 1 : 0)],
          rows: rows.map((row) => [row.parentName ? `${row.name} (${row.parentName})` : row.name, rupees(row.saleValue), percent(total ? row.saleValue / total : 0)]),
        }}>
        {groups.isError ? <p className="text-destructive">{messageOf(groups.error)}</p> : !rows ? <div className="h-60"><Progress label={`Loading ${title}`} /></div>
          : <GroupBars rows={rows} total={total!} />}
      </Card>
    )
  })
}

function GroupBars({ rows, total }: { rows: Groups[keyof Groups]; total: number }) {
  const { show, hide, node } = useTip()
  const expanded = useExpanded()
  // There can be many hundred rows, so moving the pointer must not draw them again.
  const bars = useMemo(() => {
    const most = Math.max(1, rows[0]?.saleValue ?? 0)
    return rows.map((row) => (
      <div key={row.id} onPointerLeave={hide}
        onPointerMove={(event) => show(event, row.parentName ? `${row.name} (${row.parentName})` : row.name, [
          { label: 'sales', value: rupees(row.saleValue) },
          { label: 'of total sales', value: percent(total ? row.saleValue / total : 0, 2) },
          { label: 'in the previous period', value: rupees(row.previousSaleValue) },
        ])}
        className={cn('grid grid-cols-[minmax(0,2fr)_minmax(0,3fr)] items-center gap-2 rounded text-xs hover:bg-accent', expanded ? 'py-1.5' : 'py-0.75')}>
        <span className="truncate">{row.name}{row.parentName && <span className="text-muted-foreground"> · {row.parentName}</span>}</span>
        <span className="flex items-center gap-1.5">
          <span className="h-3 rounded-r" style={{ width: `calc((100% - 5rem) * ${Math.max(0, row.saleValue) / most})`, background: 'var(--series-1)' }} />
          <span className="tabular-nums">{shortRupees(row.saleValue)}</span>
        </span>
      </div>
    ))
  }, [rows, total, expanded, show, hide])
  return (
    <>
      <div tabIndex={0} onScroll={hide} className={cn('overflow-y-auto pr-1 outline-none focus-visible:ring-2 focus-visible:ring-ring', expanded ? 'min-h-0 flex-1' : 'max-h-96')}>{bars}</div>
      <Total value={shortRupees(total)} />
      {node}
    </>
  )
}

export function TopItems({ range, place, top, onTop }: { range: Range; place?: Place; top: number; onTop: (top: number) => void }) {
  const items = useItems(range, place?.id, top)
  const expanded = useExpanded()
  const rows = items.data?.items ?? []
  return (
    <Card id="items" title={`Top ${top} selling items`} note={`${scope(place)}, by total sale value with tax`} busy={items.isPlaceholderData}
      actions={(
        <select aria-label="Number of items" value={top} onChange={(event) => onTop(Number(event.target.value))}
          className="h-7 rounded-md border border-input bg-background px-1.5 text-xs outline-none focus-visible:ring-2 focus-visible:ring-ring">
          {itemCounts.map((number) => <option key={number} value={number}>Top {number}</option>)}
        </select>
      )}>
      {items.isError ? <p className="text-destructive">{messageOf(items.error)}</p> : !items.data ? <div className="h-60"><Progress label="Loading the top selling items" /></div> : (<>
        <div className={cn('overflow-auto', expanded ? 'min-h-0 flex-1' : 'max-h-96')}>
          <table className="w-full text-xs tabular-nums">
            <thead className="sticky top-0 bg-card text-muted-foreground">
              <tr>
                <th className="w-9 pb-1.5 text-left font-medium">#</th><th className="pb-1.5 text-left font-medium">Item</th>
                <th className="pb-1.5 text-left font-medium max-sm:hidden">Category</th>
                <th className="pb-1.5 text-right font-medium">Quantity</th><th className="w-24 pb-1.5 text-right font-medium">Sales</th>
              </tr>
            </thead>
            <tbody>
              {rows.map((item, i) => (
                <tr key={item.itemId} className="border-t">
                  <td className="py-1 text-muted-foreground">{i + 1}</td>
                  <td className="py-1 pr-2">{item.itemName} <span className="text-muted-foreground">{item.skuCode}</span></td>
                  <td className="py-1 pr-2 max-sm:hidden">{item.categoryName}</td>
                  <td className="py-1 text-right">{count(item.saleQuantity)}</td>
                  <td className="py-1 text-right font-medium">{shortRupees(item.saleValue)}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
        <Total label={`Total of these ${count(rows.length)} items`} value={shortRupees(sum(rows, (item) => item.saleValue))} />
        <Total label="Total sales of all items" value={shortRupees(items.data.total)} />
      </>)}
    </Card>
  )
}
