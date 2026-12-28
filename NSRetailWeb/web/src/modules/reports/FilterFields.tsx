import { MultiSelect } from '@/components/MultiSelect'
import { Input } from '@/components/ui/input'
import { Label } from '@/components/ui/label'
import { cn } from '@/lib/utils'
import { snapToPeriod } from './dates'
import { ItemPicker } from './ItemPicker'
import { OptionPicker } from './OptionPicker'
import { branchesFor, choose } from './report-session'
import type { ReportDefinition, ReportFilter, ReportInput } from './types'

const periodTitles: Record<string, string> = { Yearly: 'Calendar Year', 'Fin. Yearly': 'Financial Year' }
type DateField = 'asOnDate' | 'fromDate' | 'toDate'

interface Props {
  definition: ReportDefinition
  input: ReportInput
  onChange: (change: Partial<ReportInput>) => void
  /** Separates the ids of the bar on top from those in the side panel. */
  scope: string
  stacked?: boolean
}

export function FilterFields({ definition, input, onChange, scope, stacked }: Props) {
  const snaps = definition.filters.some((filter) => filter.adjustsDates)

  const setPeriod = (periodicity: string) => onChange({
    periodicity,
    ...(snaps && { fromDate: snapToPeriod(input.fromDate, periodicity, 'start'), toDate: snapToPeriod(input.toDate, periodicity, 'end') }),
  })
  const setDate = (field: DateField, value: string) =>
    onChange({ [field]: snaps ? snapToPeriod(value, input.periodicity, field === 'fromDate' ? 'start' : 'end') : value })

  const control = (filter: ReportFilter, id: string) => {
    switch (filter.kind) {
      case 'date':
        return <Input id={id} type="date" className="h-8" value={input[filter.id as DateField] ?? ''} disabled={input.running}
          onChange={(event) => setDate(filter.id as DateField, event.target.value)} />
      case 'period':
        return (
          <select id={id} value={input.periodicity} disabled={input.running} onChange={(event) => setPeriod(event.target.value)}
            className="h-8 w-full rounded-md border border-input bg-card px-2 shadow-xs outline-none focus-visible:border-ring focus-visible:ring-[3px] focus-visible:ring-ring/50 disabled:opacity-50">
            {filter.periods.map((period) => <option key={period} value={period}>{periodTitles[period] ?? period}</option>)}
          </select>
        )
      case 'branches':
        return <MultiSelect id={id} className="w-full" options={branchesFor(definition, input)} value={input.branches} onChange={(branches) => onChange({ branches })} />
      case 'categories':
        return <MultiSelect id={id} className="w-full" options={definition.categories} value={input.categories} onChange={(categories) => onChange({ categories })} />
      case 'item':
        return <ItemPicker id={id} value={input.item} onChange={(item) => onChange({ item })} />
      case 'choice':
        return <OptionPicker id={id} options={filter.options} value={input.choices[filter.id]?.[0]}
          onChange={(option) => onChange(choose(definition, input, filter.id, option))} />
      case 'choices':
        return <MultiSelect id={id} className="w-full" options={filter.options} value={input.choices[filter.id] ?? []}
          onChange={(options) => onChange({ choices: { ...input.choices, [filter.id]: options } })} />
    }
  }

  return definition.filters.map((filter) => {
    const id = `${scope}-${filter.id}`
    const width = filter.kind === 'date' || filter.kind === 'period' ? 'w-34' : 'w-40'
    return (
      <div key={filter.id} className={cn('grid gap-1', stacked ? 'w-full' : width)}>
        <Label htmlFor={id} className="text-xs text-muted-foreground">{filter.label}</Label>
        {control(filter, id)}
      </div>
    )
  })
}
