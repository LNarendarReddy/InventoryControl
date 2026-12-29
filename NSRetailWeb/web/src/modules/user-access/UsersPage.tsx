import { useMutation, useQueryClient } from '@tanstack/react-query'
import { KeyRound, Pencil, ShieldCheck, Trash2, UserPlus } from 'lucide-react'
import { useState } from 'react'
import { useSession } from '@/app/session'
import { Confirm } from '@/components/Confirm'
import { PageHeader, useNotice } from '@/components/PageHeader'
import { RowButton, rowButtonsWidth } from '@/components/RowButton'
import { PagePanel } from '@/components/Panel'
import { Waiting } from '@/components/States'
import { Button } from '@/components/ui/button'
import { Select } from '@/components/ui/select'
import { change, messageOf } from '@/lib/api'
import { desktopScreen, matches } from '@/lib/use-media'
import { ResultGrid } from '@/modules/reports/ResultGrid'
import { AccessEditor } from './AccessDialog'
import { toUser, useUsers, type Rights, type Status, type UserRow } from './data'
import { useSwitch } from './switch'
import { UserForm } from './UserForm'

type Open = { kind: 'new' } | { kind: 'edit' | 'delete' | 'reset'; user: UserRow } | { kind: 'access'; user: UserRow; docked: boolean }

export function UsersPage({ rights }: { rights: NonNullable<Rights['users']> }) {
  const queryClient = useQueryClient()
  const ownName = useSession().data?.user.userName.toLowerCase()
  const [status, setStatus] = useState<Status>('active')
  const [open, setOpen] = useState<Open>()
  const [notice, setNotice] = useNotice()
  const users = useUsers(status)
  const { change: leave, setChanged, question } = useSwitch()

  const done = (text: string) => {
    setOpen(undefined)
    setNotice(text)
    void queryClient.invalidateQueries({ queryKey: ['users'] })
  }
  const remove = useMutation({
    mutationFn: (user: UserRow) => change('DELETE', `/users/${user.USERID}`),
    onSuccess: (_, user) => done(`${user.USERNAME} is now in-active.`),
  })
  const reset = useMutation({
    mutationFn: async (user: UserRow) => (await change('POST', `/users/${user.USERID}/reset-password`)).json() as Promise<{ password: string }>,
    onSuccess: ({ password }, user) => done(`Password of ${user.USERNAME} is reset. Sign in with ${password}`),
  })
  const show = (next: Open) => { remove.reset(); reset.reset(); setOpen(next) }
  const showAccess = (user: UserRow) => show({ kind: 'access', user, docked: matches(desktopScreen) })
  const nameOf = (user: UserRow) => `${user.USERNAME} (${user.FULLNAME})`

  const buttons = (user: UserRow) => {
    const active = user.USERSTATUS === 'ACTIVE', name = String(user.USERNAME)
    return (
      <>
        {rights.update && <RowButton icon={Pencil} label={`Edit ${name}`} onClick={() => show({ kind: 'edit', user })} />}
        {rights.editAccess && <RowButton icon={ShieldCheck} label={`Edit access of ${name}`} onClick={() => showAccess(user)} />}
        {rights.update && active && <RowButton icon={KeyRound} label={`Reset password of ${name}`} onClick={() => show({ kind: 'reset', user })} />}
        {rights.delete && active && name.toLowerCase() !== ownName && <RowButton danger icon={Trash2} label={`Delete ${name}`} onClick={() => show({ kind: 'delete', user })} />}
      </>
    )
  }
  const count = (rights.update ? 2 : 0) + (rights.editAccess ? 1 : 0) + (rights.delete ? 1 : 0)

  const toolbar = (
    <>
        <Select aria-label="Status" value={status} onChange={(event) => setStatus(event.target.value as Status)}>
          <option value="active">Active</option>
          <option value="inactive">In-active</option>
          <option value="all">All</option>
        </Select>
        {rights.create && <Button size="sm" onClick={() => show({ kind: 'new' })}><UserPlus /> Add user</Button>}
    </>
  )
  const access = open?.kind === 'access' ? open : undefined
  const editor = access && (
    <AccessEditor key={String(access.user.USERID)} name={String(access.user.USERNAME)} docked={access.docked} who={[access.user.USERNAME, access.user.FULLNAME, access.user.ROLENAME].filter(Boolean).join(' · ')}
      path={`/users/${access.user.USERID}/access`} onChanged={setChanged}
      onClose={() => setOpen(undefined)} onSaved={() => done(`Access of ${access.user.USERNAME} is saved.`)} />
  )

  return (
    <div className="flex h-full flex-col">
      <PageHeader title="Users" notice={notice} loading={users.isFetching && !!users.data} />
      <div className="min-h-0 flex-1">
        {users.data ? (
          <ResultGrid reportId="user-list" title="Users" result={users.data} exportPath="/users/results"
            toolbar={toolbar}
            actions={count > 0 ? { width: rowButtonsWidth(count), render: (row) => buttons(toUser(users.data, row)) } : undefined}
            isSelected={access && ((row) => toUser(users.data, row).USERID === access.user.USERID)}
            narrow={access?.docked ? {
              columns: ['USERNAME', 'BRANCHNAME'],
              onPick: (row) => { const user = toUser(users.data, row); if (user.USERID !== access.user.USERID) leave(nameOf(user), () => showAccess(user)) },
            } : undefined}
            aside={access?.docked && editor} />
        ) : <div className="flex h-full flex-col gap-4"><div className="flex gap-3 px-4 md:px-6">{toolbar}</div><div className="min-h-0 flex-1"><PagePanel><Waiting error={users.error} /></PagePanel></div></div>}
      </div>

      {open?.kind === 'new' && <UserForm onClose={() => setOpen(undefined)} onSaved={(name, password) => done(`User ${name} is saved. The first sign-in is with ${password}`)} />}
      {open?.kind === 'edit' && <UserForm user={open.user} onClose={() => setOpen(undefined)} onSaved={(name) => done(`User ${name} is saved.`)} />}
      {access && !access.docked && editor}
      {question}
      {open?.kind === 'delete' && (
        <Confirm title="Delete user" text={`Are you sure you want to delete ${nameOf(open.user)}? The user becomes in-active and can no longer sign in.`}
          error={remove.isError ? messageOf(remove.error) : undefined} onClose={() => setOpen(undefined)}>
          <Button variant="destructive" busy={remove.isPending} onClick={() => remove.mutate(open.user)}>Delete</Button>
        </Confirm>
      )}
      {open?.kind === 'reset' && (
        <Confirm title="Reset password" text={`Reset the password of ${nameOf(open.user)}? The user gets the first password again and must change it after signing in.`}
          error={reset.isError ? messageOf(reset.error) : undefined} onClose={() => setOpen(undefined)}>
          <Button busy={reset.isPending} onClick={() => reset.mutate(open.user)}>Reset password</Button>
        </Confirm>
      )}
    </div>
  )
}
