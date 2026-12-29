import { useMutation } from '@tanstack/react-query'
import { CreditCard, HardDrive } from 'lucide-react'
import { useState } from 'react'
import { ErrorText, Waiting } from '@/components/States'
import { Button } from '@/components/ui/button'
import { Checkbox } from '@/components/ui/checkbox'
import { DialogFooter } from '@/components/ui/dialog'
import { Input } from '@/components/ui/input'
import { Label } from '@/components/ui/label'
import { change, messageOf } from '@/lib/api'
import { OptionPicker } from '@/modules/reports/OptionPicker'
import { useAdmin, type Entry, type Item, type ScreenRights } from './data'
import { ListPage } from './ListPage'
import { MasterForm, Window, type Field } from './parts'

interface Gateway extends Entry { type: string }
interface Settings { first: string | null; second: string | null; hasPassword: boolean }
interface CounterForm { branches: Entry[]; gateways: Gateway[]; gatewayId: number | null; settings: Settings | null }
interface Mode extends Entry { configurable: boolean; available: boolean; gatewayId: number | null; settings: Settings }
interface CounterModes { branches: Entry[]; gateways: Gateway[]; modes: Mode[] }
interface On { onClose: () => void; onDone: (notice: string) => void }

/** What the settings of each gateway type are called. */
const settingNames = (type?: string): { first: string; second?: string; secret?: boolean } | undefined => ({
  pinelabs: { first: 'Client ID', second: 'Store ID' }, bharathpe: { first: 'Username', second: 'Password', secret: true }, mobikwik: { first: 'smid (optional)' },
}[(type ?? '').toLowerCase()])
const keepHint = 'Leave empty to keep the present password.'

export function CountersPage({ rights, clearHdd }: { rights: ScreenRights; clearHdd: boolean }) {
  return (
    <ListPage title="Branch Counters" path="/counters" noun="counter" nameColumn="COUNTERNAME" idColumn="COUNTERID" rights={rights}
      form={(item, on) => <CounterWindow item={item} {...on} />}
      actions={[
        ...(rights.update ? [{ icon: CreditCard, label: 'MOP payment gateway configuration of', open: (item: Item, on: On) => <ModesWindow item={item} {...on} /> }] : []),
        ...(clearHdd ? [{
          icon: HardDrive, label: 'Clear HDD SNo of', open: (item: Item, { onClose, onDone }: On) => (
            <MasterForm title={`Clear HDD SNo : ${item.COUNTERNAME}`} initial={{ reason: '' }} onClose={onClose} fields={() => [{ name: 'reason', label: 'Reason', kind: 'area', maxLength: 500, wide: true }]}
              save={(values) => change('POST', `/admin/counters/${item.COUNTERID}/clear-hdd-number`, values)} onSaved={() => onDone(`HDD SNo of ${item.COUNTERNAME} is cleared.`)}>
              <p className="mt-3 text-muted-foreground">Branch {String(item.BRANCHNAME)}. After this the counter can be installed on another computer.</p>
            </MasterForm>
          ),
        }] : []),
      ]} />
  )
}

function CounterWindow({ item, onClose, onDone }: { item?: Item } & On) {
  const id = (item?.COUNTERID as number | undefined) ?? 0
  const data = useAdmin<CounterForm>(`/counters/${id}/form`, true)
  const title = item ? `Edit Counter : ${item.COUNTERNAME}` : 'Add Counter'
  if (!data.data || data.isFetching) return <Window title={title} onClose={onClose}><Waiting error={data.error} /></Window>
  const { branches, gateways, gatewayId, settings } = data.data
  return (
    <MasterForm title={title} onClose={onClose} onSaved={(values) => onDone(`Counter ${values.name} is saved.`)}
      save={(values) => change(item ? 'PUT' : 'POST', `/admin/counters${item ? `/${id}` : ''}`, values)}
      onChange={(changed, old): Record<string, string> => 'gatewayId' in changed && changed.gatewayId !== old.gatewayId ? { first: '', second: '' } : {}}
      initial={{
        name: String(item?.COUNTERNAME ?? ''), branchId: (item?.BRANCHID as number) || undefined, isMobile: item?.ISMOBILECOUNTER === true,
        gatewayId: gatewayId ?? undefined, first: settings?.first ?? '', second: settings?.second ?? '',
      }}
      fields={(values) => {
        const names = settingNames(gateways.find((gateway) => gateway.id === values.gatewayId)?.type)
        const hasPassword = settings?.hasPassword === true && values.gatewayId === gatewayId
        const second: Field[] = !names?.second ? [] : [{
          name: 'second', label: names.second, kind: names.secret ? 'password' : 'text', maxLength: 200, optional: names.secret && hasPassword, hint: names.secret && hasPassword ? keepHint : undefined,
        }]
        return [
          { name: 'name', label: 'Counter Name', maxLength: 50 }, { name: 'branchId', label: 'Branch', kind: 'pick', options: branches },
          { name: 'gatewayId', label: 'Payment Gateway', kind: 'pick', options: gateways, optional: true },
          { name: 'isMobile', label: 'Is Mobile Counter', kind: 'check', disabled: !!item, hint: item ? 'Change it in the MOP payment gateway configuration.' : undefined },
          ...(names ? [{ name: 'first', label: names.first, maxLength: 200 }, ...second] : []),
        ]
      }} />
  )
}

function ModesWindow({ item, onClose, onDone }: { item: Item } & On) {
  const data = useAdmin<CounterModes>(`/counters/${item.COUNTERID}/payment-modes`, true)
  return (
    <Window wide title={`MOP Payment Gateway Configuration : ${item.COUNTERNAME}`} onClose={onClose}>
      {data.data && !data.isFetching ? <Modes item={item} {...data.data} onClose={onClose} onDone={onDone} /> : <Waiting error={data.error} />}
    </Window>
  )
}

type EditedMode = Mode & { first: string; second: string; hasPassword: boolean }

function Modes({ item, branches, gateways, modes, onClose, onDone }: { item: Item } & CounterModes & On) {
  const [name, setName] = useState(String(item.COUNTERNAME ?? ''))
  const [branchId, setBranchId] = useState((item.BRANCHID as number) || undefined)
  const [isMobile, setIsMobile] = useState(item.ISMOBILECOUNTER === true)
  const [rows, setRows] = useState<EditedMode[]>(() => modes.map((mode) => ({ ...mode, first: mode.settings.first ?? '', second: mode.settings.second ?? '', hasPassword: mode.settings.hasPassword })))
  const [problem, setProblem] = useState<string>()
  const typeOf = (row: EditedMode) => gateways.find((gateway) => gateway.id === row.gatewayId)?.type
  const shares = (row: EditedMode) => settingNames(typeOf(row))?.secret === true
  // All BharathPe modes of a counter use one sign-in.
  const sharedPassword = rows.some((row) => shares(row) && row.hasPassword)

  const set = (id: number, values: Partial<EditedMode>) => { setProblem(undefined); setRows((old) => old.map((row) => (row.id === id ? { ...row, ...values } : row))) }
  const pickGateway = (row: EditedMode, gatewayId: number) => {
    if (gatewayId === row.gatewayId) return
    const same = shares({ ...row, gatewayId }) ? rows.find((other) => other.id !== row.id && other.gatewayId === gatewayId) : undefined
    set(row.id, { gatewayId, first: same?.first ?? '', second: same?.second ?? '', hasPassword: false })
  }
  const setSetting = (row: EditedMode, values: Partial<EditedMode>) => {
    if (!shares(row)) return set(row.id, values)
    setProblem(undefined)
    setRows((old) => old.map((other) => (shares(other) ? { ...other, ...values } : other)))
  }

  const save = useMutation({
    mutationFn: () => change('PUT', `/admin/counters/${item.COUNTERID}/payment-modes`, {
      name, branchId, isMobile,
      modes: rows.filter((row) => row.available).map((row) => ({ id: row.id, gatewayId: row.configurable ? row.gatewayId : null, first: row.first, second: row.second })),
    }),
    onSuccess: () => onDone(`Payment modes of ${name} are saved.`),
  })
  const submit = () => {
    const missing = rows.find((row) => row.available && row.configurable && !row.gatewayId)
    const incomplete = rows.find((row) => {
      const names = row.available && row.configurable ? settingNames(typeOf(row)) : undefined
      return names?.second && (!row.first.trim() || (!row.second.trim() && !(names.secret && sharedPassword)))
    })
    const found = !name.trim() ? 'Please enter Counter Name.' : !branchId ? 'Please select Branch.' : missing ? `Select an active payment gateway for ${missing.name}.`
      : incomplete ? `Complete the payment gateway settings for ${incomplete.name}.` : undefined
    setProblem(found)
    if (!found) save.mutate()
  }

  return (
    <form noValidate onSubmit={(event) => { event.preventDefault(); submit() }}>
      <div className="mb-4 grid gap-x-5 gap-y-4 sm:grid-cols-2">
        <div className="grid gap-1"><Label htmlFor="modes-name">Counter Name</Label><Input id="modes-name" value={name} maxLength={50} autoComplete="off" onChange={(event) => setName(event.target.value)} /></div>
        <div className="grid gap-1"><Label htmlFor="modes-branch">Branch</Label><OptionPicker modal id="modes-branch" options={branches} value={branchId} onChange={setBranchId} /></div>
        <label className="flex items-center gap-2 text-sm"><Checkbox checked={isMobile} onCheckedChange={(on) => setIsMobile(on === true)} /> Is Mobile Counter</label>
      </div>
      <ul className="divide-y rounded-md border">
        {rows.map((row) => {
          const names = row.available && row.configurable ? settingNames(typeOf(row)) : undefined
          return (
            <li key={row.id} className="grid items-start gap-2 px-3 py-2 sm:grid-cols-[11rem_13rem_1fr]">
              <label className="flex min-h-9 items-center gap-2 font-medium">
                <Checkbox checked={row.available} onCheckedChange={(on) => set(row.id, on === true ? { available: true } : { available: false, gatewayId: null, first: '', second: '', hasPassword: false })} /> {row.name}
              </label>
              {row.configurable && row.available ? (
                <OptionPicker modal id={`gateway-${row.id}`} options={gateways} value={row.gatewayId ?? undefined} onChange={(value) => pickGateway(row, value)} />
              ) : <span className="self-center text-xs text-muted-foreground max-sm:hidden">{row.configurable ? 'Not available on this counter' : 'Needs no payment gateway'}</span>}
              {names && (
                <div className="grid gap-2 sm:grid-cols-2">
                  <Input aria-label={`${names.first} of ${row.name}`} placeholder={names.first} maxLength={200} autoComplete="off" value={row.first} onChange={(event) => setSetting(row, { first: event.target.value })} />
                  {names.second && <Input aria-label={`${names.second} of ${row.name}`} placeholder={names.secret && sharedPassword ? 'Empty keeps the password' : names.second} type={names.secret ? 'password' : 'text'}
                    maxLength={200} autoComplete={names.secret ? 'new-password' : 'off'} value={row.second} onChange={(event) => setSetting(row, { second: event.target.value })} />}
                </div>
              )}
            </li>
          )
        })}
      </ul>
      <p className="mt-2 text-xs text-muted-foreground">Tick the modes that are available on this counter. All BharathPe modes of a counter share one username and password.</p>
      {(problem || save.isError) && <ErrorText className="mt-3">{problem ?? messageOf(save.error)}</ErrorText>}
      <DialogFooter className="mt-5">
        <Button type="button" variant="outline" onClick={onClose}>Cancel</Button>
        <Button busy={save.isPending}>Save</Button>
      </DialogFooter>
    </form>
  )
}
