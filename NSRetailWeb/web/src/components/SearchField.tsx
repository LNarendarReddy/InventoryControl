import { Search } from 'lucide-react'
import type { ComponentProps } from 'react'
import { Input } from '@/components/ui/input'
import { cn } from '@/lib/utils'

/** Finds in what is on the screen. The label is also the text in the empty field. */
export const SearchField = ({ label, className, ...props }: { label: string } & ComponentProps<typeof Input>) => (
  <div className={cn('relative', className)}>
    <Search className="pointer-events-none absolute top-1/2 left-3 size-4 -translate-y-1/2 text-muted-foreground" />
    <Input placeholder={label} aria-label={label} className="pl-9" {...props} />
  </div>
)
