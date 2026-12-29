import { useQuery } from '@tanstack/react-query'
import { Loader2, Search, SlidersHorizontal } from 'lucide-react'
import { useEffect, useRef, useState } from 'react'
import { PageHeader } from '@/components/PageHeader'
import { PagePanel } from '@/components/Panel'
import { EmptyState, ErrorText, Waiting } from '@/components/States'
import { Button } from '@/components/ui/button'
import { getJson } from '@/lib/api'
import { useMedia, wideScreen } from '@/lib/use-media'
import { FilterFields } from './FilterFields'
import { OptionsPanel } from './OptionsPanel'
import { reportSession, scopeOf, selectedOptions, useReportState } from './report-session'
import { ResultGrid } from './ResultGrid'
import type { ReportDefinition } from './types'

export function ReportPage({ reportId }: { reportId: string }) {
  const definition = useQuery({
    queryKey: ['report', reportId],
    queryFn: ({ signal }) => getJson<ReportDefinition>(`/reports/${reportId}`, signal),
  })
  if (definition.data) return <Report definition={definition.data} />
  return <Waiting error={definition.error} />
}

function Report({ definition }: { definition: ReportDefinition }) {
  const session = reportSession(definition)
  const { input, result, ran, error, startedAt, seconds } = useReportState(session)
  const [panelOpen, setPanelOpen] = useState(false)
  const bar = useRef<HTMLFormElement>(null)
  const opener = useRef<HTMLButtonElement>(null)
  const docked = useMedia(wideScreen)
  const openPanel = (open: boolean) => { setPanelOpen(open); if (!open && docked) opener.current?.focus() }

  const search = () => {
    const missing = definition.filters.filter((filter) => filter.required && (
      filter.kind === 'branches' ? input.branches.length === 0
      : filter.kind === 'categories' ? input.categories.length === 0
      : filter.kind === 'choice' || filter.kind === 'choices' ? !input.choices[filter.id]?.length
      : filter.kind === 'date' ? !input[filter.id as 'asOnDate' | 'fromDate' | 'toDate']
      : false))
    if (missing.length > 0) return session.fail(`Please select ${missing.map((filter) => filter.label).join(', ')}.`)
    if (input.fromDate && input.toDate && input.fromDate > input.toDate) return session.fail('From Date must be on or before To Date.')
    void session.search()
  }

  useEffect(() => {
    const onKey = (event: KeyboardEvent) => {
      if (event.key === 'F3') {
        event.preventDefault()
        setPanelOpen(true)
      } else if (event.key === 'F2') {
        event.preventDefault()
        bar.current?.querySelector<HTMLElement>('input, select, button')?.focus()
      }
    }
    window.addEventListener('keydown', onKey)
    return () => window.removeEventListener('keydown', onKey)
  }, [])

  const hint = definition.mode ? (input.running
    ? `Today only. ${definition.mode} awaiting day closure.`
    : `${definition.mode} processed through day closure in the selected date range.`)
    : selectedOptions(definition, input).find((option) => option.hint)?.hint

  return (
    <div className="flex h-full">
    <div className="flex min-w-0 flex-1 flex-col">
      <form ref={bar} className="shrink-0 pb-4" onSubmit={(event) => { event.preventDefault(); search() }}>
        <PageHeader title={definition.title} description={hint ?? definition.note} />
        <div className="flex flex-wrap items-end gap-3 px-4 md:px-6">
          <FilterFields definition={definition} input={input} onChange={(change) => session.setInput(change)} scope="bar" />
          <div className="flex gap-3">
            <Button type="submit" size="sm" disabled={startedAt !== undefined}><Search /> Search</Button>
            <Button type="button" variant="outline-primary" size="sm" ref={opener} aria-expanded={panelOpen} onClick={() => openPanel(!panelOpen)}>
              <SlidersHorizontal /> Filters & options <kbd className="max-md:hidden rounded-sm bg-muted px-1.5 font-sans text-xs text-foreground">F3</kbd>
            </Button>
          </div>
        </div>
        {error && <ErrorText className="mt-3 px-4 md:px-6">{error}</ErrorText>}
        {result && ran && <p title={scopeOf(definition, ran)} className="mx-4 mt-4 truncate rounded-md bg-scope px-4 py-2 font-semibold md:mx-6">{scopeOf(definition, ran)}</p>}
      </form>

      <div className="relative min-h-0 flex-1">
        {result ? <ResultGrid key={result.resultId} reportId={definition.id} title={definition.title} result={result} seconds={seconds} />
          : <PagePanel>{startedAt === undefined && <EmptyState icon={Search} text="Set the filters and press Search. Press F3 to choose what the report includes." />}</PagePanel>}
        {startedAt !== undefined && <Running startedAt={startedAt} onCancel={() => session.cancel()} />}
      </div>

    </div>
      <OptionsPanel docked={docked} definition={definition} input={input} open={panelOpen} onOpenChange={openPanel}
        onChange={(change) => session.setInput(change)} onSearch={search} />
    </div>
  )
}

function Running({ startedAt, onCancel }: { startedAt: number; onCancel: () => void }) {
  const [now, setNow] = useState(() => Date.now())
  useEffect(() => {
    const timer = setInterval(() => setNow(Date.now()), 1000)
    return () => clearInterval(timer)
  }, [])
  return (
    <div role="status" className="absolute inset-0 z-20 grid place-items-center bg-background/75">
      <div className="flex items-center gap-3 rounded-xl border bg-card px-5 py-3 shadow-modal">
        <Loader2 className="size-5 animate-spin text-primary" />
        <span className="tabular-nums">Running the report, {Math.max(0, Math.floor((now - startedAt) / 1000))} s</span>
        <Button variant="outline" size="sm" onClick={onCancel}>Cancel</Button>
      </div>
    </div>
  )
}
