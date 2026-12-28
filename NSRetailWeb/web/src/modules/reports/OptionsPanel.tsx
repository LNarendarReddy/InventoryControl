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
  onChange: (change: Partial<ReportInput>) => void
  onSearch: () => void
}

/** All filters and include options of a report. Opens with F3, as in the Windows app. */
export function OptionsPanel({ definition, input, open, onOpenChange, onChange, onSearch }: Props) {
  const setRunning = (running: boolean) => {
    const { fromDate, toDate } = defaultInput(definition)
    onChange(running ? { running, periodicity: 'Daily', fromDate: daysFromToday(0), toDate: daysFromToday(0) } : { running, fromDate, toDate })
  }
  const tick = (id: string, on: boolean) =>
    onChange({ includes: definition.includes.map((option) => option.id).filter((option) => (option === id ? on : input.includes.includes(option))) })

  return (
    <Sheet open={open} onOpenChange={onOpenChange}>
      <SheetContent className="gap-0 data-[state=closed]:duration-150 data-[state=open]:duration-200">
        <SheetHeader className="border-b">
          <SheetTitle>Filters and options</SheetTitle>
          <SheetDescription>{definition.title}</SheetDescription>
        </SheetHeader>
        <form className="flex min-h-0 flex-1 flex-col" onSubmit={(event) => { event.preventDefault(); onOpenChange(false); onSearch() }}>
          <div className="min-h-0 flex-1 space-y-5 overflow-y-auto p-4">
            {definition.mode && (
              <fieldset>
                <legend className="mb-2 font-medium">View</legend>
                {[false, true].map((running) => (
                  <label key={String(running)} className="flex items-center gap-2 py-1">
                    <input type="radio" name="mode" className="accent-primary" checked={input.running === running} onChange={() => setRunning(running)} />
                    {running ? 'Running' : 'Processed'} {definition.mode}
                  </label>
                ))}
              </fieldset>
            )}
            {definition.includes.length > 0 && (
              <fieldset>
                <legend className="mb-2 font-medium">Include in the report</legend>
                {definition.includes.map((option) => (
                  <label key={option.id} className="flex items-center gap-2 rounded-sm px-1 py-1 hover:bg-accent">
                    <Checkbox checked={input.includes.includes(option.id)} onCheckedChange={(on) => tick(option.id, on === true)} />
                    {option.title}
                  </label>
                ))}
              </fieldset>
            )}
            <fieldset className="grid gap-3">
              <legend className="mb-2 font-medium">Filters</legend>
              <FilterFields definition={definition} input={input} onChange={onChange} scope="panel" stacked />
            </fieldset>
          </div>
          <div className="flex gap-2 border-t p-4">
            <Button className="flex-1">Apply and search</Button>
            <Button type="button" variant="outline" onClick={() => onChange({ item: undefined, ...defaultInput(definition) })}>Reset</Button>
          </div>
        </form>
      </SheetContent>
    </Sheet>
  )
}
