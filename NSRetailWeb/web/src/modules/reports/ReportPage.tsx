import { useQuery } from '@tanstack/react-query'
import { Loader2, SlidersHorizontal } from 'lucide-react'
import { useEffect, useRef, useState } from 'react'
import { Button } from '@/components/ui/button'
import { getJson, messageOf } from '@/lib/api'
import { FilterFields } from './FilterFields'
import { OptionsPanel } from './OptionsPanel'
import { reportSession, selectedOptions, useReportState } from './report-session'
import { ResultGrid } from './ResultGrid'
import type { ReportDefinition } from './types'

export function ReportPage({ reportId }: { reportId: string }) {
  const definition = useQuery({
    queryKey: ['report', reportId],
    queryFn: ({ signal }) => getJson<ReportDefinition>(`/reports/${reportId}`, signal),
  })
  if (definition.data) return <Report definition={definition.data} />
  return (
    <div className="grid h-full place-items-center text-muted-foreground">
      {definition.isError ? messageOf(definition.error) : <Loader2 className="size-6 animate-spin" aria-label="Loading" />}
    </div>
  )
}

function Report({ definition }: { definition: ReportDefinition }) {
  const session = reportSession(definition)
  const { input, result, error, startedAt, seconds } = useReportState(session)
  const [panelOpen, setPanelOpen] = useState(false)
  const bar = useRef<HTMLFormElement>(null)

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
    <div className="flex h-full flex-col">
      <form ref={bar} className="border-b bg-card px-4 pt-2.5 pb-3" onSubmit={(event) => { event.preventDefault(); search() }}>
        <div className="mb-2 flex flex-wrap items-baseline gap-x-3">
          <h1 className="text-base font-semibold">{definition.title}</h1>
          <p className="text-xs text-muted-foreground">{hint ?? definition.note}</p>
        </div>
        <div className="flex flex-wrap items-end gap-2">
          <FilterFields definition={definition} input={input} onChange={(change) => session.setInput(change)} scope="bar" />
          <div className="flex gap-2">
            <Button type="submit" size="sm" disabled={startedAt !== undefined}>Search</Button>
            <Button type="button" variant="outline" size="sm" onClick={() => setPanelOpen(true)}><SlidersHorizontal /> Options (F3)</Button>
          </div>
        </div>
        {error && <p role="alert" className="mt-2 text-destructive">{error}</p>}
      </form>

      <div className="relative min-h-0 flex-1">
        {result ? <ResultGrid key={result.resultId} reportId={definition.id} title={definition.title} result={result} seconds={seconds} />
          : startedAt === undefined && (
            <p className="p-8 text-center text-muted-foreground">Set the filters and press Search. Press F3 to choose what the report includes.</p>
          )}
        {startedAt !== undefined && <Running startedAt={startedAt} onCancel={() => session.cancel()} />}
      </div>

      <OptionsPanel definition={definition} input={input} open={panelOpen} onOpenChange={setPanelOpen}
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
      <div className="flex items-center gap-3 rounded-lg border bg-popover px-5 py-3 shadow-lg">
        <Loader2 className="size-5 animate-spin text-primary" />
        <span className="tabular-nums">Running the report, {Math.max(0, Math.floor((now - startedAt) / 1000))} s</span>
        <Button variant="outline" size="sm" onClick={onCancel}>Cancel</Button>
      </div>
    </div>
  )
}
