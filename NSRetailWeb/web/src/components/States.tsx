import { CircleAlert, CircleCheck, CircleSlash, LayoutGrid, Loader2, type LucideIcon } from 'lucide-react'
import type { ReactNode } from 'react'
import { messageOf } from '@/lib/api'
import { cn } from '@/lib/utils'

/** Fills the place of something that loads, or says why it could not. */
export function Waiting({ error }: { error?: unknown }) {
  return (
    <div className="grid h-full min-h-40 place-items-center p-4 text-center text-muted-foreground">
      {error ? <ErrorText>{messageOf(error)}</ErrorText> : <Loader2 className="size-6 animate-spin text-primary" aria-label="Loading" />}
    </div>
  )
}

/** Fills the place of a page or list that has nothing to show yet. */
export function EmptyState({ icon: Icon = LayoutGrid, title, text, children }: { icon?: LucideIcon; title?: string; text: ReactNode; children?: ReactNode }) {
  return (
    <div className="grid h-full place-items-center p-6 text-center">
      <div className="max-w-md">
        <span className="mx-auto mb-3 grid size-12 place-items-center rounded-full bg-selected text-selected-foreground"><Icon className="size-5" strokeWidth={1.75} /></span>
        {title && <h1 className="mb-1 type-section">{title}</h1>}
        <p className="text-muted-foreground">{text}</p>
        {children && <div className="mt-4">{children}</div>}
      </div>
    </div>
  )
}

export const ErrorText = ({ className, children }: { className?: string; children: ReactNode }) => (
  <p role="alert" className={cn('flex items-start gap-1.5 text-destructive', className)}>
    <CircleAlert className="mt-[0.2em] size-[1em] shrink-0" aria-hidden /><span className="min-w-0">{children}</span>
  </p>
)

/** Says that an action succeeded. */
export const SuccessText = ({ children }: { children: ReactNode }) => (
  <span role="status" className="flex items-start gap-1.5 font-medium text-success"><CircleCheck className="mt-[0.2em] size-[1em] shrink-0" aria-hidden />{children}</span>
)

const tones = {
  success: { icon: CircleCheck, color: 'bg-success-tint text-success' },
  neutral: { icon: CircleSlash, color: 'bg-muted text-muted-foreground' },
}

/** A short state of a record, with an icon so that it does not depend on the colour. */
export function StatusBadge({ tone, children }: { tone: keyof typeof tones; children: ReactNode }) {
  const { icon: Icon, color } = tones[tone]
  return <span className={cn('inline-flex items-center gap-1 rounded-full px-2 text-xs leading-5 font-semibold', color)}><Icon className="size-3" aria-hidden />{children}</span>
}
