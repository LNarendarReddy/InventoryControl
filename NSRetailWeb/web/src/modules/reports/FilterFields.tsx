import { MultiSelect } from '@/components/MultiSelect'
import { Input } from '@/components/ui/input'
import { Label } from '@/components/ui/label'
import { Select } from '@/components/ui/select'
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
        return <Input id={id} type="date" value={input[filter.id as DateField] ?? ''} disabled={input.running}
          onChange={(event) => setDate(filter.id as DateField, event.target.value)} />
      case 'period':
        return (
          <Select id={id} className="w-full" value={input.periodicity} disabled={input.running} onChange={(event) => setPeriod(event.target.value)}>
            {filter.periods.map((period) => <option key={period} value={period}>{periodTitles[period] ?? period}</option>)}
          </Select>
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
    const width = filter.kind === 'date' || filter.kind === 'period' ? 'w-36' : 'w-44'
    return (
      <div key={filter.id} className={cn('grid grid-cols-[minmax(0,1fr)] gap-1', stacked ? 'w-full' : `${width} max-sm:w-[calc(50%-0.375rem)]`)}>
        <Label htmlFor={id}>{filter.label}</Label>
        {control(filter, id)}
      </div>
    )
  })
}
