import type { ComponentProps } from 'react'
import { cn } from '@/lib/utils'
import { fieldClass } from './field'

/** A short list of fixed choices. For a long list use OptionPicker, which can be searched. */
export const Select = ({ className, ...props }: ComponentProps<'select'>) => (
  // The browser counts a select as read-only, so it gets the normal surface back.
  <select className={cn(fieldClass, 'px-3 text-sm enabled:bg-field', className)} {...props} />
)
