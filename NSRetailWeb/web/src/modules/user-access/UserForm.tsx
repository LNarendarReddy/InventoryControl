import { useMutation } from '@tanstack/react-query'
import { useState, type ReactNode } from 'react'
import { ErrorText, Waiting } from '@/components/States'
import { Button } from '@/components/ui/button'
import { Dialog, DialogContent, DialogFooter, DialogHeader, DialogTitle } from '@/components/ui/dialog'
import { Input } from '@/components/ui/input'
import { Label } from '@/components/ui/label'
import { change, messageOf } from '@/lib/api'
import { OptionPicker } from '@/modules/reports/OptionPicker'
import { useFormLists, type Entry, type FormLists, type UserRow } from './data'

interface Props {
  /** The user to edit. Without it the form makes a new user. */
  user?: UserRow
  onClose: () => void
  onSaved: (userName: string, firstPassword: string) => void
}

const genders = ['Male', 'Female', 'Other']

export function UserForm(props: Props) {
  const lists = useFormLists()
  return (
    <Dialog open onOpenChange={(open) => !open && props.onClose()}>
      <DialogContent className="max-h-[92dvh] overflow-y-auto sm:max-w-2xl" aria-describedby={undefined} onInteractOutside={(event) => event.preventDefault()}>
        <DialogHeader><DialogTitle>{props.user ? `Edit User : ${props.user.USERNAME}` : 'Add User'}</DialogTitle></DialogHeader>
        {lists.data ? <Fields {...props} lists={lists.data} />
          : <Waiting error={lists.error} />}
      </DialogContent>
    </Dialog>
  )
}

/** Keeps the present entry of a user in the list, also when it is no longer offered to others. */
const withPresent = <T extends Entry>(list: T[], id: number | undefined, name: unknown): Entry[] =>
  !id || list.some((entry) => entry.id === id) ? list : [{ id, name: String(name ?? id) }, ...list]

function Fields({ user, lists, onClose, onSaved }: Props & { lists: FormLists }) {
  const text = (name: string) => String(user?.[name] ?? '')
  const id = (name: string) => (user?.[name] as number | null | undefined) || undefined
  const [form, setForm] = useState({
    userName: text('USERNAME'), fullName: text('FULLNAME'), phone: text('CNUMBER'), email: text('EMAIL'),
    gender: user ? genders.indexOf(text('GENDER')) : -1, roleId: id('ROLEID'), reportingLeadId: id('REPORTINGLEADID'),
    categoryId: id('CATEGORYID'), subCategoryId: id('SUBCATEGORYID'), branchId: id('BRANCHID'),
  })
  const [checked, setChecked] = useState(false)
  const set = (values: Partial<typeof form>) => setForm((old) => ({ ...old, ...values }))

  const save = useMutation({
    mutationFn: async () => (await change(user ? 'PUT' : 'POST', user ? `/users/${user.USERID}` : '/users', { ...form, gender: form.gender < 0 ? null : form.gender })).json() as Promise<{ firstPassword: string | null }>,
    onSuccess: ({ firstPassword }) => onSaved(form.userName.trim(), firstPassword ?? ''),
  })
  const missing = {
    userName: !form.userName.trim(), fullName: !form.fullName.trim(), phone: !form.phone.trim(), email: !form.email.trim(), gender: form.gender < 0,
    roleId: !form.roleId, reportingLeadId: !form.reportingLeadId, categoryId: !form.categoryId, branchId: !form.branchId,
  }
  const submit = () => {
    setChecked(true)
    if (!Object.values(missing).some(Boolean)) save.mutate()
  }

  const field = (name: keyof typeof form, label: string, control: ReactNode) => (
    <div className="grid content-start gap-1">
      <Label htmlFor={`user-${name}`}>{label}</Label>
      {control}
      {checked && missing[name as keyof typeof missing] && <ErrorText className="text-xs">Mandatory</ErrorText>}
    </div>
  )
  const input = (name: 'userName' | 'fullName' | 'phone' | 'email', label: string, type = 'text') => field(name, label,
    <Input id={`user-${name}`} type={type} value={form[name]} maxLength={50} autoComplete="off" onChange={(event) => set({ [name]: event.target.value })} />)
  const pick = (name: 'roleId' | 'reportingLeadId' | 'branchId', label: string, options: Entry[]) => field(name, label,
    <OptionPicker modal id={`user-${name}`} options={options} value={form[name]} onChange={(value) => set({ [name]: value })} />)

  const ownSubCategory = form.categoryId === id('CATEGORYID') ? id('SUBCATEGORYID') : undefined
  const subCategories = withPresent(lists.subCategories.filter((entry) => entry.categoryId === form.categoryId), ownSubCategory, user?.SUBCATEGORYNAME)

  return (
    <form noValidate onSubmit={(event) => { event.preventDefault(); submit() }}>
      <div className="grid gap-x-5 gap-y-4 sm:grid-cols-2">
        {input('userName', 'User Name')}
        {input('fullName', 'Full Name')}
        {input('phone', 'Phone Number', 'tel')}
        {input('email', 'Email', 'email')}
        <fieldset className="grid content-start gap-1">
          <legend className="mb-1 type-label">Gender</legend>
          <div className="flex h-9 items-center gap-4">
            {genders.map((title, value) => (
              <label key={title} className="flex items-center gap-2">
                <input type="radio" name="gender" checked={form.gender === value} onChange={() => set({ gender: value })} /> {title}
              </label>
            ))}
          </div>
          {checked && missing.gender && <ErrorText className="text-xs">Mandatory</ErrorText>}
        </fieldset>
        {pick('roleId', 'Role', withPresent(lists.roles, id('ROLEID'), user?.ROLENAME))}
        {pick('reportingLeadId', 'Reporting Lead', withPresent(lists.leads, id('REPORTINGLEADID'), user?.REPORTINGLEAD))}
        {pick('branchId', 'Branch', withPresent(lists.branches, id('BRANCHID'), user?.BRANCHNAME))}
        {field('categoryId', 'Category', (
          <OptionPicker modal id="user-categoryId" options={withPresent(lists.categories, id('CATEGORYID'), user?.CATEGORYNAME)} value={form.categoryId}
            onChange={(categoryId) => set({ categoryId, subCategoryId: categoryId === form.categoryId ? form.subCategoryId : undefined })} />
        ))}
        {field('subCategoryId', 'Sub Category', (
          <div className="flex gap-2">
            <div className="min-w-0 flex-1">
              <OptionPicker modal id="user-subCategoryId" options={subCategories} value={form.subCategoryId} onChange={(subCategoryId) => set({ subCategoryId })} />
            </div>
            <Button type="button" variant="outline" size="sm" disabled={!form.subCategoryId} onClick={() => set({ subCategoryId: undefined })}>Clear</Button>
          </div>
        ))}
      </div>
      <p className="mt-4 text-xs text-muted-foreground">
        {!user ? 'The user gets the access of the role, and must change the first password after signing in.'
          : form.roleId !== id('ROLEID') ? <span className="font-medium text-warning">The role is changed. On saving, the present access of this user is replaced by the access of the new role.</span>
          : 'Use Edit access in the list to change what this user can open.'}
      </p>
      {save.isError && <ErrorText className="mt-3">{messageOf(save.error)}</ErrorText>}
      <DialogFooter className="mt-5">
        <Button type="button" variant="outline" onClick={onClose}>Cancel</Button>
        <Button busy={save.isPending}>Save</Button>
      </DialogFooter>
    </form>
  )
}
