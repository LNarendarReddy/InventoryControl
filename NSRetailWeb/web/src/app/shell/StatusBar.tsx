import { useEffect, useRef, useState } from 'react'
import { versionDate } from '@/app/build-info'
import type { Session } from '@/app/session'
import { cn } from '@/lib/utils'

const syncInterval = 2 * 60 * 60 // Seconds, as in the Windows app.
const startedAt = Date.now()

const clock = (seconds: number) =>
  [Math.floor(seconds / 3600), Math.floor(seconds / 60) % 60, seconds % 60].map((part) => String(part).padStart(2, '0')).join(':')

export function StatusBar({ session, refreshedAt, onRefreshDue }: { session: Session; refreshedAt: number; onRefreshDue: () => void }) {
  const [now, setNow] = useState(() => Date.now())
  const askedFor = useRef(0)
  const nextSync = Math.max(0, syncInterval - Math.max(0, Math.floor((now - refreshedAt) / 1000)))

  useEffect(() => {
    const timer = setInterval(() => setNow(Date.now()), 1000)
    return () => clearInterval(timer)
  }, [])
  useEffect(() => {
    if (nextSync > 0 || askedFor.current === refreshedAt) return
    askedFor.current = refreshedAt
    onRefreshDue()
  }, [nextSync, refreshedAt, onRefreshDue])

  return (
    <footer className="flex h-7 shrink-0 items-center gap-5 overflow-hidden bg-chrome px-3 text-xs whitespace-nowrap text-chrome-foreground tabular-nums">
      <span className={cn('max-md:hidden', nextSync < 600 && 'text-[oklch(0.75_0.16_25)]')}>Next app sync in : {clock(nextSync)}</span>
      <span className="max-md:hidden">Total up time : {clock(Math.max(0, Math.floor((now - startedAt) / 1000)))}</span>
      <span className="ml-auto truncate">Logged In User : {session.user.fullName}</span>
      <span>Version : {__APP_VERSION__} ({versionDate}) - {session.database}</span>
    </footer>
  )
}
