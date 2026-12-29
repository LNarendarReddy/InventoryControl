import { useMutation } from '@tanstack/react-query'
import { useState, type ReactNode } from 'react'
import { Confirm } from '@/components/Confirm'
import { ErrorText } from '@/components/States'
import { Button } from '@/components/ui/button'
import { Checkbox } from '@/components/ui/checkbox'
import { Dialog, DialogContent, DialogFooter, DialogHeader, DialogTitle } from '@/components/ui/dialog'
import { Input } from '@/components/ui/input'
import { Label } from '@/components/ui/label'
import { Textarea } from '@/components/ui/textarea'
import { messageOf } from '@/lib/api'
import { cn } from '@/lib/utils'
import { OptionPicker } from '@/modules/reports/OptionPicker'
import type { Entry } from './data'

/** A window that closes only with its buttons, so a click beside it does not lose what was entered. */
export function Window({ title, wide, onClose, children }: { title: string; wide?: boolean; onClose: () => void; children: ReactNode }) {
  return (
    <Dialog open onOpenChange={(open) => !open && onClose()}>
      <DialogContent className={cn('max-h-[92dvh] overflow-y-auto', wide ? 'sm:max-w-4xl' : 'sm:max-w-2xl')} aria-describedby={undefined}
        onInteractOutside={(event) => event.preventDefault()}>
        <DialogHeader><DialogTitle>{title}</DialogTitle></DialogHeader>
        {children}
      </DialogContent>
    </Dialog>
  )
}

/** Asks first, then runs the action and shows its error in the same window. */
export function Ask<T>({ title, text, button, destructive, run, onClose, onDone }: {
  title: string; text: ReactNode; button: string; destructive?: boolean; run: () => Promise<T>; onClose: () => void; onDone: (result: T) => void
}) {
  const action = useMutation({ mutationFn: run, onSuccess: onDone })
  return (
    <Confirm title={title} text={text} error={action.isError ? messageOf(action.error) : undefined} onClose={() => !action.isPending && onClose()}>
      <Button variant={destructive ? 'destructive' : 'default'} busy={action.isPending} onClick={() => action.mutate()}>
        {button}
      </Button>
    </Confirm>
  )
}

export type Values = Record<string, string | number | boolean | undefined>
export interface Field {
  name: string
  label: string
  kind?: 'text' | 'area' | 'number' | 'password' | 'pick' | 'check'
  options?: Entry[]
  maxLength?: number
  /** The highest number that fits. */
  max?: number
  optional?: boolean
  disabled?: boolean
  wide?: boolean
  hint?: string
}

const isMissing = (field: Field, value: Values[string]) =>
  !field.optional && !field.disabled && field.kind !== 'check' && (value === undefined || String(value).trim() === '')
const numberError = (field: Field, value: Values[string]) => {
  if (field.kind !== 'number' || value === undefined || value === '') return undefined
  if (!/^\d+(\.\d{1,2})?$/.test(String(value).trim())) return 'Enter a number with at most two decimals'
  return Number(value) > (field.max ?? 100) ? `At most ${field.max ?? 100}` : undefined
}

/** The form of a master record. The fields may depend on what is entered. */
export function MasterForm({ title, initial, fields, save, onChange, onClose, onSaved, children }: {
  title: string
  initial: Values
  fields: (values: Values) => Field[]
  save: (values: Values) => Promise<unknown>
  /** Changes other values together with the entered one. */
  onChange?: (changed: Values, old: Values) => Values
  onClose: () => void
  onSaved: (values: Values) => void
  children?: ReactNode
}) {
  const [values, setValues] = useState(initial)
  const [checked, setChecked] = useState(false)
  const shown = fields(values)
  const saving = useMutation({
    mutationFn: () => save(Object.fromEntries(shown.map((field) => {
      const value = values[field.name]
      return [field.name, field.kind === 'number' ? (value === undefined || value === '' ? undefined : Number(value)) : value]
    }))),
    onSuccess: () => onSaved(values),
  })
  const set = (changed: Values) => setValues((old) => ({ ...old, ...changed, ...onChange?.(changed, old) }))
  const submit = () => {
    setChecked(true)
    if (!shown.some((field) => isMissing(field, values[field.name]) || numberError(field, values[field.name]))) saving.mutate()
  }

  const control = (field: Field) => {
    const value = values[field.name], id = `field-${field.name}`
    if (field.kind === 'pick') return (
      <div className="flex gap-2">
        <div className="min-w-0 flex-1">
          <OptionPicker modal id={id} options={field.options ?? []} value={value as number | undefined} onChange={(picked) => set({ [field.name]: picked })} />
        </div>
        {field.optional && <Button type="button" variant="outline" size="sm" disabled={!value} onClick={() => set({ [field.name]: undefined })}>Clear</Button>}
      </div>
    )
    if (field.kind === 'area') return (
      <Textarea id={id} rows={3} value={String(value ?? '')} maxLength={field.maxLength} disabled={field.disabled} onChange={(event) => set({ [field.name]: event.target.value })} />
    )
    return (
      <Input id={id} type={field.kind === 'password' ? 'password' : 'text'} inputMode={field.kind === 'number' ? 'decimal' : undefined} value={String(value ?? '')}
        maxLength={field.maxLength} disabled={field.disabled} autoComplete={field.kind === 'password' ? 'new-password' : 'off'}
        onChange={(event) => set({ [field.name]: event.target.value })} />
    )
  }

  return (
    <Window title={title} onClose={onClose}>
      <form noValidate onSubmit={(event) => { event.preventDefault(); submit() }}>
        <div className="grid gap-x-5 gap-y-4 sm:grid-cols-2">
          {shown.map((field) => {
            const error = !checked ? undefined : isMissing(field, values[field.name]) ? 'Mandatory' : numberError(field, values[field.name])
            return (
              <div key={field.name} className={cn('grid content-start gap-1', field.wide && 'sm:col-span-2')}>
                {field.kind === 'check' ? (
                  <label className="flex min-h-9 items-center gap-2 text-sm">
                    <Checkbox checked={values[field.name] === true} disabled={field.disabled} onCheckedChange={(on) => set({ [field.name]: on === true })} /> {field.label}
                  </label>
                ) : <><Label htmlFor={`field-${field.name}`}>{field.label}</Label>{control(field)}</>}
                {field.hint && <p className="text-xs text-muted-foreground">{field.hint}</p>}
                {error && <ErrorText className="text-xs">{error}</ErrorText>}
              </div>
            )
          })}
        </div>
        {children}
        {saving.isError && <ErrorText className="mt-3">{messageOf(saving.error)}</ErrorText>}
        <DialogFooter className="mt-5">
          <Button type="button" variant="outline" onClick={onClose}>Cancel</Button>
          <Button busy={saving.isPending}>Save</Button>
        </DialogFooter>
      </form>
    </Window>
  )
}
