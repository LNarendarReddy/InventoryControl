import { Store } from 'lucide-react'
import { cn } from '@/lib/utils'

export const Brand = ({ className }: { className?: string }) => (
  <div className={cn('flex shrink-0 items-center gap-2.5 text-lg font-bold tracking-[-0.02em]', className)}>
    <span className="grid size-8 place-items-center rounded-md bg-brand text-brand-foreground"><Store className="size-4.5" /></span>
    <span>Victory Bazars</span>
  </div>
)
