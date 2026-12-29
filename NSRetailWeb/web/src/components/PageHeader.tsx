import { Loader2, RefreshCw } from 'lucide-react'
import { useEffect, useState, type ReactNode } from 'react'
import { Button } from '@/components/ui/button'
import { cn } from '@/lib/utils'
import { SuccessText } from './States'

interface Props {
  title: string
  description?: ReactNode
  /** The dashboard has a larger title. */
  large?: boolean
  /** The result of the last action, from useNotice. */
  notice?: string
  loading?: boolean
  onRefresh?: () => void
  className?: string
  /** Filters and buttons of the page. */
  children?: ReactNode
}

/** The top of every page: its title, with the filters and buttons at the right. */
export function PageHeader({ title, description, large, notice, loading, onRefresh, className, children }: Props) {
  return (
    <div className={cn('flex shrink-0 flex-wrap items-center gap-x-4 gap-y-3 px-4 pt-4 pb-4 md:px-6 md:pt-6 md:pb-5', className)}>
      <div className="min-w-0">
        <h1 className={large ? 'type-dashboard' : 'type-page'}>{title}</h1>
        {description && <div className="mt-0.5 text-muted-foreground">{description}</div>}
      </div>
      {loading && <Loader2 className="size-4 animate-spin text-primary" aria-label="Loading" />}
      {notice && <SuccessText>{notice}</SuccessText>}
      {(children || onRefresh) && (
        <div className="flex flex-wrap items-center gap-3 max-md:has-[select]:w-full ml-auto">
          {children}
          {onRefresh && <Button variant="outline" size="icon-sm" aria-label="Refresh" title="Refresh" onClick={onRefresh}><RefreshCw /></Button>}
        </div>
      )}
    </div>
  )
}

/** A message that goes away by itself. */
export function useNotice() {
  const [notice, setNotice] = useState<string>()
  useEffect(() => {
    if (!notice) return
    const timer = setTimeout(() => setNotice(undefined), 8000)
    return () => clearTimeout(timer)
  }, [notice])
  return [notice, setNotice] as const
}
