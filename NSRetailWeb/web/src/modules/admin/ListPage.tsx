import { useQueryClient } from '@tanstack/react-query'
import { Pencil, Plus, Trash2, type LucideIcon } from 'lucide-react'
import { useState, type ReactNode } from 'react'
import { PageHeader, useNotice } from '@/components/PageHeader'
import { RowButton, rowButtonsWidth } from '@/components/RowButton'
import { PagePanel } from '@/components/Panel'
import { Waiting } from '@/components/States'
import { Button } from '@/components/ui/button'
import { change } from '@/lib/api'
import { ResultGrid } from '@/modules/reports/ResultGrid'
import type { ReportResult } from '@/modules/reports/types'
import { toItem, useAdmin, type Item, type ScreenRights } from './data'
import { Ask } from './parts'

interface Closing { onClose: () => void; onDone: (notice: string) => void }
export interface RowAction {
  icon: LucideIcon
  label: string
  /** For what deletes or removes. */
  danger?: boolean
  shows?: (item: Item) => boolean
  open: (item: Item, closing: Closing) => ReactNode
}

interface Props {
  title: string
  /** Address of the list. New, edit and delete use it as well. */
  path: string
  query?: string
  noun: string
  nameColumn: string
  idColumn: string
  rights: ScreenRights
  form: (item: Item | undefined, closing: Closing) => ReactNode
  deletes?: (item: Item) => boolean
  deleteText?: (name: string) => string
  actions?: RowAction[]
  toolbar?: ReactNode
}

/** A master list with its buttons. Each record opens in a window. */
export function ListPage({ title, path, query = '', noun, nameColumn, idColumn, rights, form, deletes, deleteText, actions = [], toolbar }: Props) {
  const queryClient = useQueryClient()
  const list = useAdmin<ReportResult>(path + query)
  const [open, setOpen] = useState<(closing: Closing) => ReactNode>()
  const [notice, setNotice] = useNotice()
  const closing: Closing = {
    onClose: () => setOpen(undefined),
    onDone: (text) => { setOpen(undefined); setNotice(text); void queryClient.invalidateQueries({ queryKey: ['admin'] }) },
  }
  const show = (content: (closing: Closing) => ReactNode) => setOpen(() => content)
  const nameOf = (item: Item) => String(item[nameColumn] ?? '')

  const all: RowAction[] = [
    ...(rights.update ? [{ icon: Pencil, label: 'Edit', open: (item, on) => form(item, on) } satisfies RowAction] : []),
    ...actions,
    ...(rights.delete ? [{
      icon: Trash2, label: 'Delete', danger: true, shows: deletes, open: (item, { onClose, onDone }) => (
        <Ask title={`Delete ${noun}`} text={deleteText?.(nameOf(item)) ?? `Are you sure you want to delete ${nameOf(item)}?`} button="Delete" destructive
          run={() => change('DELETE', `/admin${path}/${item[idColumn]}`)} onClose={onClose} onDone={() => onDone(`${nameOf(item)} is deleted.`)} />
      ),
    } satisfies RowAction] : []),
  ]

  const tools = <>{toolbar}{rights.create && <Button size="sm" onClick={() => show((on) => form(undefined, on))}><Plus /> New {noun}</Button>}</>

  return (
    <div className="flex h-full flex-col">
      <PageHeader title={title} notice={notice} loading={list.isFetching && !!list.data} onRefresh={() => list.refetch()} />
      <div className="min-h-0 flex-1">
        {list.data ? (
          <ResultGrid reportId={`admin${path}`} title={title} result={list.data} toolbar={tools} exportPath="/admin/results"
            actions={all.length > 0 ? {
              width: rowButtonsWidth(all.length),
              render: (row) => {
                const item = toItem(list.data, row)
                return all.filter((action) => action.shows?.(item) ?? true).map((action) => (
                  <RowButton key={action.label} danger={action.danger} icon={action.icon} label={`${action.label} ${nameOf(item)}`} onClick={() => show((on) => action.open(item, on))} />
                ))
              },
            } : undefined} />
        ) : <div className="flex h-full flex-col gap-4"><div className="flex gap-3 px-4 md:px-6">{tools}</div><div className="min-h-0 flex-1"><PagePanel><Waiting error={list.error} /></PagePanel></div></div>}
      </div>
      {open?.(closing)}
    </div>
  )
}
