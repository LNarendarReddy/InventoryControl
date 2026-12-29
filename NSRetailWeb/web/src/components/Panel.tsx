import type { ReactNode } from 'react'
import { cn } from '@/lib/utils'

/** The white surface with a border that holds a table, a list, or the message shown in their place. */
export const Panel = ({ className, children }: { className?: string; children: ReactNode }) => (
  <section className={cn('overflow-hidden rounded-md border bg-card', className)}>{children}</section>
)

/** A panel that takes the rest of the page below its header. */
export const PagePanel = ({ children }: { children: ReactNode }) => (
  <div className="h-full px-4 pb-4 md:px-6 md:pb-6"><Panel className="h-full">{children}</Panel></div>
)
