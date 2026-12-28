import { Check, ChevronDown } from 'lucide-react'
import { useState } from 'react'
import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { Popover, PopoverContent, PopoverTrigger } from '@/components/ui/popover'
import { cn } from '@/lib/utils'

const searchFrom = 10
const shownAtMost = 100

interface Props {
  id: string
  options: { id: number; name: string }[]
  value?: number
  onChange: (option: number) => void
}

/** Picks one entry of a list. A long list, such as the suppliers, can be searched. Also used on the dashboard. */
export function OptionPicker({ id, options, value, onChange }: Props) {
  const [open, setOpen] = useState(false)
  const [search, setSearch] = useState('')
  const text = search.trim().toLowerCase()
  const found = text ? options.filter((option) => option.name.toLowerCase().includes(text)) : options
  const pick = (option: number) => { onChange(option); setOpen(false); setSearch('') }

  return (
    <Popover open={open} onOpenChange={(next) => { setOpen(next); setSearch('') }}>
      <PopoverTrigger asChild>
        <Button id={id} type="button" variant="outline" size="sm" className="w-full min-w-0 justify-between font-normal">
          <span className="truncate">{options.find((option) => option.id === value)?.name}</span>
          <ChevronDown className="opacity-60" />
        </Button>
      </PopoverTrigger>
      <PopoverContent align="start" className="w-80 max-w-[90vw] p-2">
        {options.length > searchFrom && (
          <Input value={search} onChange={(event) => setSearch(event.target.value)} placeholder="Search" aria-label="Search the list" className="mb-1 h-8"
            onKeyDown={(event) => { if (event.key === 'Enter') { event.preventDefault(); if (text && found.length > 0) pick(found[0].id) } }} />
        )}
        <div className="max-h-72 overflow-y-auto">
          {found.slice(0, shownAtMost).map((option) => (
            <button key={option.id} type="button" aria-pressed={option.id === value} onClick={() => pick(option.id)}
              className="flex w-full items-center gap-2 rounded-sm px-1.5 py-1 text-left hover:bg-accent focus-visible:bg-accent">
              <Check className={cn('size-4 shrink-0', option.id !== value && 'invisible')} />
              {option.name}
            </button>
          ))}
          {found.length === 0 && <p className="px-1.5 py-2 text-muted-foreground">Nothing matches.</p>}
          {found.length > shownAtMost && <p className="px-1.5 py-2 text-muted-foreground">Type to see the other {found.length - shownAtMost}.</p>}
        </div>
      </PopoverContent>
    </Popover>
  )
}