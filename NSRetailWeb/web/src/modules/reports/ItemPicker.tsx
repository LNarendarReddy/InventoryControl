import { keepPreviousData, useQuery } from '@tanstack/react-query'
import { ChevronDown, X } from 'lucide-react'
import { useEffect, useState } from 'react'
import { ErrorText } from '@/components/States'
import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { Popover, PopoverContent, PopoverTrigger } from '@/components/ui/popover'
import { getJson, messageOf } from '@/lib/api'
import type { ItemCode } from './types'

export function ItemPicker({ id, value, onChange }: { id: string; value?: ItemCode; onChange: (value?: ItemCode) => void }) {
  const [open, setOpen] = useState(false)
  const [text, setText] = useState('')
  const [search, setSearch] = useState('')
  useEffect(() => {
    const timer = setTimeout(() => setSearch(text.trim()), 250)
    return () => clearTimeout(timer)
  }, [text])
  const items = useQuery({
    queryKey: ['items', search],
    queryFn: ({ signal }) => getJson<ItemCode[]>(`/reports/items?search=${encodeURIComponent(search)}`, signal),
    enabled: open && search.length >= 2,
    placeholderData: keepPreviousData,
  })
  const pick = (item?: ItemCode) => { onChange(item); setOpen(false); setText('') }

  return (
    <div className="flex">
      <Popover open={open} onOpenChange={setOpen}>
        <PopoverTrigger asChild>
          <Button id={id} type="button" variant="outline" size="sm" className="w-full min-w-0 flex-1 justify-between bg-field font-medium">
            <span className="truncate">{value ? `${value.code} - ${value.name}` : 'All items'}</span>
            <ChevronDown className="opacity-60" />
          </Button>
        </PopoverTrigger>
        <PopoverContent align="start" className="w-104 max-w-[90vw] p-2">
          <Input value={text} onChange={(event) => setText(event.target.value)} placeholder="Item code, SKU code or name" aria-label="Search items" />
          <div className="mt-1 max-h-72 overflow-y-auto">
            {search.length < 2 ? <p className="px-2 py-2 text-muted-foreground">Type at least two characters.</p>
              : items.isError ? <ErrorText className="px-2 py-2">{messageOf(items.error)}</ErrorText>
              : items.data?.length === 0 ? <p className="px-2 py-2 text-muted-foreground">No item matches.</p>
              : items.data?.map((item) => (
                <button key={item.itemCodeId} type="button" onClick={() => pick(item)} className="block w-full focus-inset rounded-sm px-2 py-1.5 text-left hover:bg-accent">
                  <span className="block truncate">{item.name}</span>
                  <span className="text-xs text-muted-foreground">Item {item.code}, SKU {item.skuCode}</span>
                </button>
              )) ?? <p className="px-2 py-2 text-muted-foreground">Searching…</p>}
          </div>
        </PopoverContent>
      </Popover>
      {value && <Button type="button" variant="ghost" size="icon-sm" aria-label="Clear item" onClick={() => pick()}><X /></Button>}
    </div>
  )
}
