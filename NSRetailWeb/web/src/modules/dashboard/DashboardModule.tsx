import { useQueryClient } from '@tanstack/react-query'
import { Loader2 } from 'lucide-react'
import { useCallback, useEffect, useMemo, useRef, useState } from 'react'
import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { messageOf } from '@/lib/api'
import { OptionPicker } from '@/modules/reports/OptionPicker'
import type { ReportInput } from '@/modules/reports/types'
import { itemCounts, preloadDashboard, presetRange, presets, useBranches, useStatus, useSummary, type Cost, type Preset, type Range } from './data'
import { ExpansionContext, useExpansion } from './expand'
import { clock, fullDate } from './format'
import { useOpenReport } from './open-report'
import { Progress } from './parts'
import {
  Alerts, BranchShare, Categories, DailySales, DispatchVersusSales, Figures, PurchaseVersusSales, RankedBranches, SalesGroups, TodaySales, TopItems,
} from './sections'
import './dashboard.css'

// Kept while the user works in other modules.
let choice: { preset: Preset; custom?: Range; cost: Cost; branch?: number; top: number; expanded?: string } = { preset: 'month', cost: 'Avg', top: itemCounts[0] }

const select = 'h-8 rounded-md border border-input bg-background px-2 text-sm outline-none focus-visible:ring-2 focus-visible:ring-ring'

const allBranches = 0

export default function DashboardModule() {
  const client = useQueryClient()
  const status = useStatus()
  const openReport = useOpenReport()
  const [{ preset, custom, cost, branch, top, expanded }, setChoice] = useState(choice)
  const [error, setError] = useState<string>()

  useEffect(() => { void preloadDashboard(client) }, [client])

  const change = useCallback((next: Partial<typeof choice>) => setChoice(choice = { ...choice, ...next }), [])
  const scroller = useRef<HTMLDivElement>(null)
  const setExpanded = useCallback((id?: string) => change({ expanded: id }), [change])
  const expand = useExpansion(expanded, setExpanded, scroller)
  const expansion = useMemo(() => ({ id: expanded, set: expand }), [expanded, expand])
  const filled = status.data?.dataTill ? status.data : undefined
  const range = filled && (preset === 'custom' && custom ? custom : presetRange(preset === 'custom' ? 'month' : preset, filled))
  const branches = useBranches()
  const place = branches.data?.find(({ id }) => id === branch)
  // Three sections always compare all branches, so their figures are read apart from those of the selected branch.
  const company = useSummary(range)
  const selected = useSummary(range, place?.id)

  const open = async (reportId: string, input: Partial<ReportInput>) => {
    setError(undefined)
    try {
      await openReport(reportId, { fromDate: range?.from, toDate: range?.to, ...input })
    } catch (problem) {
      setError(messageOf(problem))
    }
  }

  if (status.isError) return <Notice text={messageOf(status.error)} onRetry={() => status.refetch()} />
  if (status.isPending)
    return <div className="grid h-full place-items-center text-muted-foreground"><Loader2 className="size-6 animate-spin" aria-label="Loading" /></div>
  if (!filled || !range)
    return <Notice text="The dashboard has no data yet. It appears after the dashboard job runs for the first time." onRetry={() => status.refetch()} />

  const first = filled.firstDate!.slice(0, 10), last = filled.dataTill!.slice(0, 10)
  const setDate = (edge: keyof Range, value: string) => {
    if (!value || value < first || value > last) return
    const next = { ...range, [edge]: value }
    if (next.from > next.to) next[edge === 'from' ? 'to' : 'from'] = value
    change({ preset: 'custom', custom: next })
  }

  const props = { range, cost, firstDate: first, open }
  const all = company.data && { ...props, summary: company.data, busy: company.isPlaceholderData }
  const own = selected.data && { ...props, summary: selected.data, busy: selected.isPlaceholderData, place }
  const failed = company.isError ? company : selected.isError ? selected : undefined
  const waiting = <Waiting hidden={!!expanded} />
  return (
    <div className="flex h-full flex-col">
      <div className="flex shrink-0 flex-wrap items-center gap-x-3 gap-y-2 border-b bg-card px-4 py-2.5">
        <h1 className="text-base font-semibold">Dashboard</h1>
        <select aria-label="Period" className={select} value={preset}
          onChange={(event) => change({ preset: event.target.value as Preset, custom: range })}>
          {presets.map(({ id, name }) => <option key={id} value={id}>{name}</option>)}
        </select>
        <div className="flex items-center gap-1.5">
          <Input type="date" aria-label="From date" className="h-8 w-36" value={range.from} min={first} max={last}
            onChange={(event) => setDate('from', event.target.value)} />
          <span className="text-muted-foreground">to</span>
          <Input type="date" aria-label="To date" className="h-8 w-36" value={range.to} min={first} max={last}
            onChange={(event) => setDate('to', event.target.value)} />
        </div>
        <label className="flex items-center gap-1.5 text-muted-foreground">
          Cost price
          <select className={`${select} text-foreground`} value={cost} onChange={(event) => change({ cost: event.target.value as Cost })}>
            <option value="Avg">Average cost</option>
            <option value="Latest">Latest cost</option>
          </select>
        </label>
        <div className="flex items-center gap-1.5 text-muted-foreground">
          <label htmlFor="dashboard-branch">Branch</label>
          <div className="w-48 text-foreground">
            <OptionPicker id="dashboard-branch" options={[{ id: allBranches, name: 'All branches' }, ...branches.data ?? []]} value={place?.id ?? allBranches}
              onChange={(id) => change({ branch: id === allBranches ? undefined : id })} />
          </div>
        </div>
        <p className="ml-auto" title={filled.completedDate ? `Stored on ${fullDate(filled.completedDate)} at ${clock(filled.completedDate)}` : undefined}>
          <span className="text-muted-foreground">Data till</span> <strong className="font-semibold">{fullDate(last)}</strong>
        </p>
      </div>
      {error && <p role="alert" className="px-4 pt-3 text-destructive">{error}</p>}

      <div ref={scroller} className="dashboard min-h-0 flex-1 overflow-y-auto">
        <ExpansionContext value={expansion}>
          <main className={expanded ? 'flex h-full flex-col p-4' : 'mx-auto grid max-w-[1800px] grid-cols-1 gap-4 p-4 xl:grid-cols-2'}>
            <TodaySales place={place} />
            {failed && <div className="xl:col-span-2"><Notice text={messageOf(failed.error)} onRetry={() => failed.refetch()} /></div>}
            {own ? <><Figures {...own} /><PurchaseVersusSales {...own} /><DailySales {...own} /></> : !selected.isError && <>{waiting}{waiting}</>}
            {all ? <BranchShare {...all} /> : !company.isError && waiting}
            {own && <DispatchVersusSales {...own} />}
            {all ? <><Alerts {...all} /><RankedBranches {...all} /></> : !company.isError && waiting}
            {own && <Categories {...own} />}
            <TopItems range={range} place={place} top={top} onTop={(count) => change({ top: count })} />
            <SalesGroups range={range} place={place} />
          </main>
        </ExpansionContext>
      </div>
    </div>
  )
}

/** A section before its first figures arrive. */
const Waiting = ({ hidden }: { hidden: boolean }) =>
  hidden ? null : <div className="h-72 rounded-xl border bg-card p-4"><Progress /></div>

function Notice({ text, onRetry }: { text: string; onRetry: () => void }) {
  return (
    <div className="grid h-full place-items-center p-6 text-center">
      <div><p className="mb-3 text-muted-foreground">{text}</p><Button variant="outline" onClick={onRetry}>Try again</Button></div>
    </div>
  )
}
