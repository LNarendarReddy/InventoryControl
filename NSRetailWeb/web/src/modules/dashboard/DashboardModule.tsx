import { useQueryClient } from '@tanstack/react-query'
import { ChartNoAxesColumn } from 'lucide-react'
import { useCallback, useEffect, useMemo, useRef, useState } from 'react'
import { PageHeader } from '@/components/PageHeader'
import { EmptyState, ErrorText, Waiting as Loading } from '@/components/States'
import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { Select } from '@/components/ui/select'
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
    return <Loading />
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
  const waiting = (span: string) => <Waiting hidden={!!expanded} span={span} />
  return (
    <div className="flex h-full flex-col">
      <PageHeader title="Dashboard" large>
        {/* On a phone the filters take three rows. */}
        <div className="grid w-full grid-cols-2 gap-3 md:contents">
        <Select aria-label="Period" value={preset}
          onChange={(event) => change({ preset: event.target.value as Preset, custom: range })}>
          {presets.map(({ id, name }) => <option key={id} value={id}>{name}</option>)}
        </Select>
        <div className="col-span-2 row-start-2 flex items-center gap-1.5">
          <Input type="date" aria-label="From date" className="flex-1 md:w-38" value={range.from} min={first} max={last}
            onChange={(event) => setDate('from', event.target.value)} />
          <span className="text-muted-foreground">to</span>
          <Input type="date" aria-label="To date" className="flex-1 md:w-38" value={range.to} min={first} max={last}
            onChange={(event) => setDate('to', event.target.value)} />
        </div>
        <label className="flex items-center gap-2 type-label">
          <span className="max-md:sr-only">Cost price</span>
          <Select className="max-md:w-full" value={cost} onChange={(event) => change({ cost: event.target.value as Cost })}>
            <option value="Avg">Average cost</option>
            <option value="Latest">Latest cost</option>
          </Select>
        </label>
        <div className="col-span-2 flex items-center gap-2 type-label">
          <label htmlFor="dashboard-branch">Branch</label>
          <div className="max-md:flex-1 md:w-48">
            <OptionPicker id="dashboard-branch" options={[{ id: allBranches, name: 'All branches' }, ...branches.data ?? []]} value={place?.id ?? allBranches}
              onChange={(id) => change({ branch: id === allBranches ? undefined : id })} />
          </div>
        </div>
        </div>
      </PageHeader>
      {error && <ErrorText className="px-4 pb-4 md:px-6">{error}</ErrorText>}

      <div ref={scroller} className="dashboard min-h-0 flex-1 overflow-y-auto">
        <ExpansionContext value={expansion}>
          <main className={expanded ? 'flex h-full flex-col px-4 pt-1 pb-4 md:px-6 md:pb-6' : 'grid grid-cols-1 gap-4 px-4 pt-1 pb-4 md:px-6 md:pb-6 xl:grid-cols-10'}>
            <TodaySales place={place} />
            {!expanded && (
              <div className="-mb-1 flex flex-wrap items-baseline justify-between gap-x-4 xl:col-span-10">
                <h2 className="type-section">Period overview</h2>
                <p className="text-muted-foreground" title={filled.completedDate ? `Stored on ${fullDate(filled.completedDate)} at ${clock(filled.completedDate)}` : undefined}>Data till <strong className="font-semibold text-foreground">{fullDate(last)}</strong></p>
              </div>
            )}
            {failed && <div className="xl:col-span-10"><Notice text={messageOf(failed.error)} onRetry={() => failed.refetch()} /></div>}
            {own ? <><Figures {...own} /><DailySales {...own} /></> : !selected.isError && <>{waiting('xl:col-span-10')}{waiting('xl:col-span-6')}</>}
            {all ? <Alerts {...all} /> : !company.isError && waiting('xl:col-span-4')}
            {all ? <BranchShare {...all} /> : !company.isError && waiting('xl:col-span-10')}
            {own && <><DispatchVersusSales {...own} /><PurchaseVersusSales {...own} /></>}
            {all ? <RankedBranches {...all} /> : !company.isError && waiting('xl:col-span-5')}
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
const Waiting = ({ hidden, span }: { hidden: boolean; span: string }) =>
  hidden ? null : <div className={`h-72 rounded-lg border bg-card p-4 ${span}`}><Progress /></div>

function Notice({ text, onRetry }: { text: string; onRetry: () => void }) {
  return (
    <EmptyState icon={ChartNoAxesColumn} text={text}><Button variant="outline" onClick={onRetry}>Try again</Button></EmptyState>
  )
}
