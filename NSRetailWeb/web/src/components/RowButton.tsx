import type { LucideIcon } from 'lucide-react'
import { cn } from '@/lib/utils'

/** The width of so many buttons in front of a row. */
export const rowButtonsWidth = (count: number) => count * 36 + 9

/** A button in front of a row of a list. Danger is for what deletes or removes. */
export function RowButton({ icon: Icon, label, danger, onClick }: { icon: LucideIcon; label: string; danger?: boolean; onClick: () => void }) {
  return (
    <button type="button" aria-label={label} title={label} onClick={onClick}
      className={cn('focus-inset grid size-9 shrink-0 place-items-center rounded-md', danger ? 'text-destructive hover:bg-destructive-tint' : 'text-link hover:bg-selected hover:text-selected-foreground')}>
      <Icon className="size-4" />
    </button>
  )
}
