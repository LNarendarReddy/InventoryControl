import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { ChevronRight, X } from 'lucide-react'
import { useEffect, useMemo, useRef, useState } from 'react'
import { Confirm } from '@/components/Confirm'
import { Panel } from '@/components/Panel'
import { ErrorText, Waiting } from '@/components/States'
import { Button } from '@/components/ui/button'
import { Dialog, DialogContent, DialogDescription, DialogHeader, DialogTitle } from '@/components/ui/dialog'
import { change, getJson, messageOf } from '@/lib/api'
import { cn } from '@/lib/utils'
import { actions, type AccessItem, type AccessList } from './data'

interface Props {
  name: string
  /** Whose access it is, such as the user name, full name and role. */
  who: string
  path: string
  /** Beside the list instead of in a window. */
  docked?: boolean
  /** Told whether there are changes that are not saved. */
  onChanged?: (changed: boolean) => void
  /** A role can pass its changes on to all its users. */
  forRole?: boolean
  onClose: () => void
  onSaved: () => void
}

/** The permissions of a user or a role. */
export function AccessEditor({ name, who, path, docked, ...props }: Props) {
  const panel = useRef<HTMLDivElement>(null)
  // The focus moves into the panel, and back to the button of the row when the panel closes.
  useEffect(() => {
    if (!docked) return
    panel.current?.focus()
    return () => { setTimeout(() => { if (!document.querySelector('[data-access-editor]')) document.querySelector<HTMLElement>(`[aria-label="Edit access of ${CSS.escape(name)}"]`)?.focus() }) }
  }, [docked, name])
  // Always read again, and never refreshed while the ticks are being changed.
  const access = useQuery({
    queryKey: ['access-list', path], queryFn: ({ signal }) => getJson<AccessList>(path, signal), gcTime: 0, staleTime: Infinity, refetchOnWindowFocus: false,
  })
  const content = access.data ? <Tree path={path} loaded={access.data} {...props} /> : <Waiting error={access.error} />
  if (docked)
    return (
      <div ref={panel} data-access-editor tabIndex={-1} role="region" aria-label={`Edit access of ${who}`}
        className="flex min-w-0 flex-2 flex-col gap-4 rounded-lg border bg-card p-4 outline-none max-lg:absolute max-lg:inset-0 max-lg:z-20"
        onKeyDown={(event) => { if (event.key === 'Escape' && !event.defaultPrevented) props.onClose() }}>
        <div className="flex items-start gap-2">
          <div className="min-w-0 flex-1"><h2 className="type-section">Edit access</h2><p className="truncate text-muted-foreground">{who}</p></div>
          <Button variant="ghost" size="icon" aria-label="Close" onClick={props.onClose}><X /></Button>
        </div>
        {content}
      </div>
    )
  return (
    <Dialog open onOpenChange={(open) => !open && props.onClose()}>
      <DialogContent className="flex h-[92dvh] flex-col p-3 sm:max-w-3xl md:p-5" onInteractOutside={(event) => event.preventDefault()}>
        <DialogHeader>
          <DialogTitle className="type-section">Edit access</DialogTitle>
          <DialogDescription>{who}</DialogDescription>
        </DialogHeader>
        {content}
      </DialogContent>
    </Dialog>
  )
}

function Tree({ path, loaded, forRole, onClose, onSaved, onChanged }: Omit<Props, 'name' | 'who' | 'docked'> & { loaded: AccessList }) {
  const queryClient = useQueryClient()
  const [{ items, granted }] = useState(loaded)
  const [ticked, setTicked] = useState(() => new Set(granted))
  const [closed, setClosed] = useState(() => new Set<number>())
  const [removing, setRemoving] = useState<AccessItem>()
  const [asking, setAsking] = useState(false)

  const byId = useMemo(() => new Map(items.map((item) => [item.id, item])), [items])
  const children = useMemo(() => {
    const map = new Map<number | null, AccessItem[]>()
    for (const item of items) map.set(item.parentId, [...(map.get(item.parentId) ?? []), item])
    return map
  }, [items])
  const before = useMemo(() => new Set(granted), [granted])
  const added = [...ticked].filter((id) => !before.has(id)), removed = granted.filter((id) => !ticked.has(id))

  const isChanged = added.length + removed.length > 0
  useEffect(() => { onChanged?.(isChanged); return () => onChanged?.(false) }, [isChanged, onChanged])

  /** Every action of a line and of all lines under it. */
  const below = (item: AccessItem): number[] =>
    [...actions.map((action) => item[action]).filter((id) => id !== null), ...(children.get(item.id) ?? []).flatMap(below)]

  const tick = (item: AccessItem, id: number) => setTicked((old) => {
    const next = new Set(old).add(id)
    for (let line: AccessItem | undefined = item; line; line = line.parentId === null ? undefined : byId.get(line.parentId))
      if (line.view !== null) next.add(line.view)
    return next
  })
  const untick = (ids: number[]) => setTicked((old) => new Set([...old].filter((id) => !ids.includes(id))))
  const toggle = (item: AccessItem, id: number) => {
    if (!ticked.has(id)) tick(item, id)
    else if (id === item.view && below(item).some((other) => other !== id && ticked.has(other))) setRemoving(item)
    else untick([id])
  }

  const save = useMutation({
    mutationFn: (applyToUsers: boolean) => change('PUT', path, { added, removed, applyToUsers }),
    // The change may concern the signed-in user, whose header then shows other modules.
    onSuccess: async () => { onSaved(); await Promise.all([queryClient.invalidateQueries({ queryKey: ['session'] }), queryClient.invalidateQueries({ queryKey: ['user-access'] })]) },
  })

  const lines = (parent: number | null, level: number): React.ReactNode => (children.get(parent) ?? []).map((item) => {
    const hasChildren = children.has(item.id), isClosed = closed.has(item.id)
    return [
      <tr key={item.id} className={cn(level === 0 && 'bg-muted font-bold')}>
        <td className="wrap-anywhere" style={{ paddingLeft: `calc(12px + ${level} * var(--indent))` }}>
          {hasChildren ? (
            <button type="button" aria-expanded={!isClosed} className="focus-inset inline-flex items-center gap-1 text-left"
              onClick={() => setClosed((old) => { const next = new Set(old); if (!next.delete(item.id)) next.add(item.id); return next })}>
              <ChevronRight className={cn('size-3.5 shrink-0 transition-transform', !isClosed && 'rotate-90')} /> {item.title}
            </button>
          ) : <span className="block pl-4.5">{item.title}</span>}
        </td>
        {actions.map((action) => {
          const id = item[action]
          return (
            <td key={action} className={cn('px-0! text-center', id !== null && ticked.has(id) !== before.has(id) && 'bg-selected')}>
              {id === null ? <span className="font-normal text-muted-foreground" title="Not available">—</span> : (
                <input type="checkbox" aria-label={`${item.title}: ${action}`} checked={ticked.has(id)} onChange={() => toggle(item, id)} />
              )}
            </td>
          )
        })}
      </tr>,
      hasChildren && !isClosed && lines(item.id, level + 1),
    ]
  })

  return (
    <>
      <Panel className="@container min-h-0 flex-1 overflow-auto">
        <table className="data-table table-fixed [--indent:6px] sm:[--indent:16px]">
          <thead>
            <tr>
              <th>Permission</th>
              {actions.map((action) => <th key={action} className="w-9 px-0! text-center capitalize max-sm:align-bottom max-sm:[writing-mode:vertical-rl] sm:w-14 @2xl:w-20">{action}</th>)}
            </tr>
          </thead>
          <tbody>{lines(null, 0)}</tbody>
        </table>
      </Panel>
      {save.isError && !asking && <ErrorText>{messageOf(save.error)}</ErrorText>}
      <p className="text-xs text-muted-foreground">— = not available for this entry. A blue cell marks what you changed. Ticking an action also ticks View on every level above it.</p>
      <div className="flex flex-wrap items-center justify-end gap-3 border-t pt-4">
        <span role="status" className="mr-auto text-muted-foreground">
          {!isChanged ? 'No changes yet.' : `${added.length} added, ${removed.length} removed`}
        </span>
        <Button variant="outline" onClick={onClose}>Cancel</Button>
        <Button busy={save.isPending} disabled={!isChanged} onClick={() => (forRole ? setAsking(true) : save.mutate(false))}>
          Save changes
        </Button>
      </div>

      {removing && (
        <Confirm title="Remove View" text={`Removing View from ${removing.title} removes the access to everything under it. Continue?`} onClose={() => setRemoving(undefined)}>
          <Button onClick={() => { untick(below(removing)); setRemoving(undefined) }}>Remove</Button>
        </Confirm>
      )}
      {asking && (
        <Confirm title="Apply to users" text="Do you want to apply the same changes to all users under the role? New users of the role get the changes in both cases."
          error={save.isError ? messageOf(save.error) : undefined} onClose={() => setAsking(false)}>
          <Button variant="outline" disabled={save.isPending} onClick={() => save.mutate(false)}>Only the role</Button>
          <Button disabled={save.isPending} onClick={() => save.mutate(true)}>Role and its users</Button>
        </Confirm>
      )}
    </>
  )
}
