import { ChevronDown } from 'lucide-react'
import { useMemo, useState } from 'react'
import { Button } from '@/components/ui/button'
import { Checkbox } from '@/components/ui/checkbox'
import { Input } from '@/components/ui/input'
import { Popover, PopoverContent, PopoverTrigger } from '@/components/ui/popover'
import { cn } from '@/lib/utils'

interface Props {
  id?: string
  options: { id: number; name: string }[]
  value: number[]
  onChange: (value: number[]) => void
  className?: string
}

/** A searchable list with tick boxes, like the checked combo box in the Windows app. */
export function MultiSelect({ id, options, value, onChange, className }: Props) {
  const [search, setSearch] = useState('')
  const ticked = useMemo(() => new Set(value), [value])
  const shown = options.filter((option) => option.name.toLowerCase().includes(search.trim().toLowerCase()))
  const allShown = shown.length > 0 && shown.every((option) => ticked.has(option.id))
  const someShown = shown.some((option) => ticked.has(option.id))

  const text = value.length === 0 ? 'None selected'
    : value.length === options.length && options.length > 1 ? `All (${options.length})`
    : value.length <= 2 ? options.filter((option) => ticked.has(option.id)).map((option) => option.name).join(', ')
    : `${value.length} of ${options.length} selected`

  const set = (ids: number[], on: boolean) => {
    const next = new Set(ticked)
    ids.forEach((optionId) => (on ? next.add(optionId) : next.delete(optionId)))
    onChange(options.filter((option) => next.has(option.id)).map((option) => option.id))
  }

  return (
    <Popover onOpenChange={() => setSearch('')}>
      <PopoverTrigger asChild>
        <Button id={id} type="button" variant="outline" size="sm" className={cn('justify-between bg-field font-medium', className)}>
          <span className="truncate">{text}</span>
          <ChevronDown className="opacity-60" />
        </Button>
      </PopoverTrigger>
      <PopoverContent align="start" className="w-72 p-2">
        <Input value={search} onChange={(event) => setSearch(event.target.value)} placeholder="Search" aria-label="Search the list" className="mb-2" />
        <label className="flex items-center gap-2 border-b px-2 pb-2">
          <Checkbox checked={allShown ? true : someShown ? 'indeterminate' : false} disabled={shown.length === 0}
            onCheckedChange={() => set(shown.map((option) => option.id), !allShown)} />
          {search ? 'Select all shown' : 'Select all'}
        </label>
        <div className="max-h-72 overflow-y-auto pt-1">
          {shown.map((option) => (
            <label key={option.id} className="flex items-center gap-2 rounded-sm px-2 py-1.5 hover:bg-accent">
              <Checkbox checked={ticked.has(option.id)} onCheckedChange={(on) => set([option.id], on === true)} />
              {option.name}
            </label>
          ))}
          {shown.length === 0 && <p className="px-1.5 py-2 text-muted-foreground">Nothing matches.</p>}
        </div>
      </PopoverContent>
    </Popover>
  )
}
