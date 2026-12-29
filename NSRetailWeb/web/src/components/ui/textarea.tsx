import type { ComponentProps } from 'react'
import { cn } from '@/lib/utils'
import { fieldClass } from './field'

export const Textarea = ({ className, ...props }: ComponentProps<'textarea'>) => (
  <textarea className={cn(fieldClass, 'h-auto w-full px-3 py-2 text-base max-md:h-auto md:text-sm', className)} {...props} />
)
