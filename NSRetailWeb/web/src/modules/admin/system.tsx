import { useQueryClient } from '@tanstack/react-query'
import { Copy, Rocket, Trash2 } from 'lucide-react'
import { useState, type ReactNode } from 'react'
import { PageHeader, useNotice } from '@/components/PageHeader'
import { RowButton, rowButtonsWidth } from '@/components/RowButton'
import { PagePanel, Panel } from '@/components/Panel'
import { Waiting } from '@/components/States'
import { Button } from '@/components/ui/button'
import { Checkbox } from '@/components/ui/checkbox'
import { change } from '@/lib/api'
import { ResultGrid } from '@/modules/reports/ResultGrid'
import type { ReportResult, ReportRow } from '@/modules/reports/types'
import { toItem, useAdmin, type Item } from './data'
import { Ask } from './parts'

export function PosReleasesPage() {
  const queryClient = useQueryClient()
  const releases = useAdmin<{ appVersion: string | null; dbVersion: string | null; counters: ReportResult }>('/pos-releases')
  const [ticked, setTicked] = useState<ReadonlySet<number>>(new Set())
  const [asking, setAsking] = useState<number[]>()
  const [notice, setNotice] = useNotice()
  const data = releases.data
  const idAt = data?.counters.columns.findIndex((column) => column.name === 'COUNTERID') ?? -1
  const idOf = (row: ReportRow) => row[idAt] as number
  const tick = (ids: number[], on: boolean) => setTicked((old) => {
    const next = new Set(old)
    for (const id of ids) if (on) next.add(id); else next.delete(id)
    return next
  })
  const names = (ids: number[]) => ids.length === 1 ? String(toItem(data!.counters, data!.counters.rows.find((row) => idOf(row) === ids[0])!).COUNTERNAME) : `${ids.length} selected counters`
  return (
    <div className="flex h-full flex-col">
      <PageHeader title="POS Release Management"
        description={data && <>Latest App Version : <b className="text-foreground">{data.appVersion ?? 'none'}</b>, Latest DB Version : <b className="text-foreground">{data.dbVersion ?? 'none'}</b></>}
        notice={notice} loading={releases.isFetching && !!data} onRefresh={() => releases.refetch()} />
      <div className="min-h-0 flex-1">
        {data ? (
          <ResultGrid reportId="admin/pos-releases" title="POS Releases" result={data.counters} exportPath="/admin/results" isSelected={(row) => ticked.has(idOf(row))}
            toolbar={<Button size="sm" disabled={ticked.size === 0} onClick={() => setAsking([...ticked])}><Rocket /> Release Build{ticked.size > 0 && ` (${ticked.size})`}</Button>} actions={{
            width: rowButtonsWidth(2),
            header: (rows) => {
              const ids = rows.map(idOf), count = ids.filter((id) => ticked.has(id)).length
              return <Checkbox aria-label="Select all shown counters" className="ml-1.5" checked={count === 0 ? false : count === ids.length ? true : 'indeterminate'} onCheckedChange={(on) => tick(ids, on === true)} />
            },
            render: (row) => (
              <>
                <Checkbox aria-label={`Select ${toItem(data.counters, row).COUNTERNAME}`} className="mr-1.5 ml-1.5" checked={ticked.has(idOf(row))} onCheckedChange={(on) => tick([idOf(row)], on === true)} />
                <RowButton icon={Rocket} label={`Release build to ${toItem(data.counters, row).COUNTERNAME}`} onClick={() => setAsking([idOf(row)])} />
              </>
            ),
          }} />
        ) : <PagePanel><Waiting error={releases.error} /></PagePanel>}
      </div>
      {asking && data && (
        <Ask title="Release Build" text={`Release App Version ${data.appVersion} and DB Version ${data.dbVersion} to ${names(asking)}?`} button="Release" onClose={() => setAsking(undefined)}
          run={async () => (await change('POST', '/admin/pos-releases', { counterIds: asking })).json() as Promise<{ count: number }>}
          onDone={({ count }) => { setAsking(undefined); setTicked(new Set()); setNotice(`Build released to ${count} counter(s).`); void queryClient.invalidateQueries({ queryKey: ['admin'] }) }} />
      )}
    </div>
  )
}

export function SyncStatusPage({ canDelete }: { canDelete: boolean }) {
  const list = useAdmin<ReportResult>('/sync-status')
  const [asking, setAsking] = useState<Item>()
  const [notice, setNotice] = useNotice()
  return (
    <div className="flex h-full flex-col">
      <PageHeader title="Sync Status" notice={notice} loading={list.isFetching && !!list.data} onRefresh={() => list.refetch()} />
      <div className="min-h-0 flex-1">
        {list.data ? (
          <ResultGrid reportId="admin/sync-status" title="Sync Status" result={list.data} toolbar={null} exportPath="/admin/results" actions={canDelete ? {
            width: rowButtonsWidth(1), render: (row) => {
              const item = toItem(list.data, row)
              return <RowButton danger icon={Trash2} label={`Delete sync status of ${item.LOCATIONNAME}`} onClick={() => setAsking(item)} />
            },
          } : undefined} />
        ) : <PagePanel><Waiting error={list.error} /></PagePanel>}
      </div>
      {asking && (
        <Ask title="Delete sync status" button="Delete" destructive onClose={() => setAsking(undefined)}
          text={`Are you sure you want to delete the sync status of ${asking.LOCATIONNAME}? All its entries from the cloud are removed, so the location receives that data again from the start.`}
          run={() => change('DELETE', `/admin/sync-status/${asking.LOCATIONID}`)}
          onDone={() => { setNotice(`Sync status of ${asking.LOCATIONNAME} is deleted.`); setAsking(undefined); void list.refetch() }} />
      )}
    </div>
  )
}

function TaskPage({ title, text, button, question, run }: { title: string; text: ReactNode; button: string; question: string; run: () => Promise<string> }) {
  const [asking, setAsking] = useState(false)
  const [output, setOutput] = useState<string>()
  const [copied, setCopied] = useState(false)
  return (
    <div className="flex h-full flex-col">
      <PageHeader title={title} />
      <Panel className="mx-4 mb-4 flex min-h-0 max-w-3xl flex-col items-start gap-4 rounded-lg p-4 md:mx-6 md:mb-6">
        <p className="max-w-2xl text-muted-foreground">{text}</p>
        <Button onClick={() => setAsking(true)}>{button}</Button>
        {output !== undefined && (
          <>
            <pre role="status" className="max-h-full min-h-0 w-full overflow-auto rounded-md border bg-muted p-3 whitespace-pre-wrap">{output}</pre>
            <Button variant="outline" size="sm" onClick={() => void navigator.clipboard.writeText(output).then(() => setCopied(true))}><Copy /> {copied ? 'Copied' : 'Copy'}</Button>
          </>
        )}
      </Panel>
      {asking && <Ask title={title} text={question} button={button} run={run} onClose={() => setAsking(false)} onDone={(result) => { setOutput(result); setCopied(false); setAsking(false) }} />}
    </div>
  )
}

export const ClearTestSalesPage = () => (
  <TaskPage title="Clear test sales" button="Clear test sales" question="Are you sure you want to clear test data?"
    text="Makes dispatches for the items sold in the test branches RVP-TEST and RVP-PATTI, so their stock is no longer negative. This can take some minutes."
    run={async () => ((await (await change('POST', '/admin/maintenance/clear-test-sales')).json()) as { text: string }).text} />
)

export const ClearProcedureCachePage = () => (
  <TaskPage title="Clear Procedure Cache" button="Clear cache" question="Clear the procedure cache of the NSRetail database?"
    text="The database makes new plans for its procedures. Use this when a report or screen suddenly became slow. The first use of each screen after it is a little slower."
    run={async () => { await change('POST', '/admin/maintenance/clear-procedure-cache'); return 'Database procedure cache cleared' }} />
)
