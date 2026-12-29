import { useQueryClient } from '@tanstack/react-query'
import { ShieldCheck } from 'lucide-react'
import { useState } from 'react'
import { PageHeader, useNotice } from '@/components/PageHeader'
import { PagePanel, Panel } from '@/components/Panel'
import { SearchField } from '@/components/SearchField'
import { Waiting } from '@/components/States'
import { Button } from '@/components/ui/button'
import { desktopScreen, matches } from '@/lib/use-media'
import { AccessEditor } from './AccessDialog'
import { useRoles, type Entry } from './data'
import { useSwitch } from './switch'

export function RolesPage({ canEdit }: { canEdit: boolean }) {
  const queryClient = useQueryClient()
  const roles = useRoles()
  const [open, setOpen] = useState<{ role: Entry; docked: boolean }>()
  const [search, setSearch] = useState('')
  const [notice, setNotice] = useNotice()
  const { change, setChanged, question } = useSwitch()
  const shown = roles.data?.filter((role) => role.name.toLowerCase().includes(search.trim().toLowerCase()))
  const show = (role: Entry) => {
    if (role.id !== open?.role.id) change(role.name, () => { setNotice(undefined); setOpen({ role, docked: matches(desktopScreen) }) })
  }
  return (
    <div className="flex h-full flex-col">
      <PageHeader title="Roles" notice={notice} />
      {!shown ? <div className="min-h-0 flex-1"><PagePanel><Waiting error={roles.error} /></PagePanel></div> : (
        <div className="flex min-h-0 flex-1 flex-col gap-4 px-4 pb-4 md:px-6 md:pb-6">
          <SearchField label="Find in roles" className="w-60 max-sm:w-full" value={search} onChange={(event) => setSearch(event.target.value)} />
          <div className="relative flex min-h-0 flex-1 gap-4">
            <Panel className="h-fit max-h-full min-w-0 max-w-3xl flex-1 overflow-y-auto">
              <table className="data-table">
                <thead><tr><th>Role Name</th><th><span className="sr-only">Edit access</span></th></tr></thead>
                <tbody>
                  {shown.map((role) => (
                    <tr key={role.id} aria-current={open?.role.id === role.id || undefined} className={open?.docked ? 'cursor-pointer' : undefined} onClick={open?.docked ? () => show(role) : undefined}>
                      <td className="font-medium">{role.name}</td>
                      <td className="py-1! text-right">
                        {canEdit && (
                          <Button variant="ghost" size="sm" className="text-link" aria-label={`Edit access of ${role.name}`} onClick={(event) => { event.stopPropagation(); show(role) }}>
                            <ShieldCheck /> <span className={open?.docked ? 'sr-only' : undefined}>Edit access</span>
                          </Button>
                        )}
                      </td>
                    </tr>
                  ))}
                  {shown.length === 0 && <tr><td colSpan={2} className="text-muted-foreground">No role matches.</td></tr>}
                </tbody>
              </table>
            </Panel>
            {open && (
              <AccessEditor key={open.role.id} name={open.role.name} docked={open.docked} who={`Role ${open.role.name}`} path={`/roles/${open.role.id}/access`} forRole onChanged={setChanged} onClose={() => setOpen(undefined)}
                onSaved={() => { setNotice(`Access of ${open.role.name} is saved.`); setOpen(undefined); void queryClient.invalidateQueries({ queryKey: ['user-access'] }) }} />
            )}
          </div>
        </div>
      )}
      {question}
    </div>
  )
}
