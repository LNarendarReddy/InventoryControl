import { X } from 'lucide-react'
import { useEffect, useRef } from 'react'
import { Button } from '@/components/ui/button'
import { Checkbox } from '@/components/ui/checkbox'
import { Sheet, SheetContent, SheetDescription, SheetHeader, SheetTitle } from '@/components/ui/sheet'
import { daysFromToday } from './dates'
import { FilterFields } from './FilterFields'
import { defaultInput } from './report-session'
import type { ReportDefinition, ReportInput } from './types'

interface Props {
  definition: ReportDefinition
  input: ReportInput
  open: boolean
  onOpenChange: (open: boolean) => void
  /** Beside the result instead of over it. It then stays open after a search. */
  docked: boolean
  onChange: (change: Partial<ReportInput>) => void
  onSearch: () => void
}

/** All filters and include options of a report. Opens with F3, as in the Windows app. */
export function OptionsPanel({ definition, input, open, onOpenChange, docked, onChange, onSearch }: Props) {
  const setRunning = (running: boolean) => {
    const { fromDate, toDate } = defaultInput(definition)
    onChange(running ? { running, periodicity: 'Daily', fromDate: daysFromToday(0), toDate: daysFromToday(0) } : { running, fromDate, toDate })
  }
  const tick = (id: string, on: boolean) =>
    onChange({ includes: definition.includes.map((option) => option.id).filter((option) => (option === id ? on : input.includes.includes(option))) })

  const panel = useRef<HTMLElement>(null)
  const isDocked = open && docked
  useEffect(() => { if (isDocked) panel.current?.focus() }, [isDocked])

  const form = (
        <form className="flex min-h-0 flex-1 flex-col" onSubmit={(event) => { event.preventDefault(); if (!docked) onOpenChange(false); onSearch() }}>
          <div className="min-h-0 flex-1 space-y-5 overflow-y-auto p-4">
            {definition.mode && (
              <fieldset>
                <legend className="mb-2 font-bold">View</legend>
                {[false, true].map((running) => (
                  <label key={String(running)} className="flex items-center gap-2 rounded-sm px-2 py-1.5 hover:bg-accent">
                    <input type="radio" name="mode" checked={input.running === running} onChange={() => setRunning(running)} />
                    {running ? 'Running' : 'Processed'} {definition.mode}
                  </label>
                ))}
              </fieldset>
            )}
            {definition.includes.length > 0 && (
              <fieldset>
                <legend className="mb-2 font-bold">Include in the report</legend>
                {definition.includes.map((option) => (
                  <label key={option.id} className="flex items-center gap-2 rounded-sm px-2 py-1.5 hover:bg-accent">
                    <Checkbox checked={input.includes.includes(option.id)} onCheckedChange={(on) => tick(option.id, on === true)} />
                    {option.title}
                  </label>
                ))}
              </fieldset>
            )}
            <fieldset className="grid gap-3">
              <legend className="mb-2 font-bold">Filters</legend>
              <FilterFields definition={definition} input={input} onChange={onChange} scope="panel" stacked />
            </fieldset>
          </div>
          <div className="flex gap-2 border-t p-4">
            <Button className="flex-1">Apply and search</Button>
            <Button type="button" variant="outline" onClick={() => onChange({ item: undefined, ...defaultInput(definition) })}>Reset</Button>
          </div>
        </form>
  )

  if (docked)
    return open && (
      <aside ref={panel} tabIndex={-1} aria-label="Filters and options" className="flex w-80 shrink-0 flex-col border-l bg-card outline-none"
        onKeyDown={(event) => { if (event.key === 'Escape' && !event.defaultPrevented) onOpenChange(false) }}>
        <div className="flex items-start gap-2 border-b p-4">
          <div className="min-w-0 flex-1"><h2 className="type-section">Filters and options</h2><p className="text-muted-foreground">{definition.title}</p></div>
          <Button variant="ghost" size="icon" aria-label="Close" onClick={() => onOpenChange(false)}><X /></Button>
        </div>
        {form}
      </aside>
    )
  return (
    <Sheet open={open} onOpenChange={onOpenChange}>
      <SheetContent className="gap-0 data-[state=closed]:duration-150 data-[state=open]:duration-200">
        <SheetHeader className="border-b">
          <SheetTitle className="type-section">Filters and options</SheetTitle>
          <SheetDescription>{definition.title}</SheetDescription>
        </SheetHeader>
        {form}
      </SheetContent>
    </Sheet>
  )
}
