import { useQueryClient } from '@tanstack/react-query'
import { useCallback, useEffect, useState } from 'react'
import { Outlet } from 'react-router'
import type { Session } from '@/app/session'
import { messageOf, post } from '@/lib/api'
import { Header } from './Header'
import { StatusBar } from './StatusBar'

/** The header and status bar stay in place on every page. Only the middle changes. */
export function AppShell({ session, onSignedOut }: { session: Session; onSignedOut: () => void }) {
  const queryClient = useQueryClient()
  const [refreshedAt, setRefreshedAt] = useState(() => Date.now())
  const [refreshing, setRefreshing] = useState(false)
  const [notice, setNotice] = useState<string>()

  const refresh = useCallback(async () => {
    setRefreshing(true)
    try {
      await post('/app/refresh')
      await queryClient.invalidateQueries()
      setNotice('Data refreshed.')
    } catch (error) {
      setNotice(messageOf(error))
    } finally {
      setRefreshing(false)
      setRefreshedAt(Date.now())
    }
  }, [queryClient])

  useEffect(() => {
    if (!notice) return
    const timer = setTimeout(() => setNotice(undefined), 4000)
    return () => clearTimeout(timer)
  }, [notice])

  return (
    <div className="flex h-full flex-col">
      <Header session={session} refreshing={refreshing} onRefresh={refresh} onSignedOut={onSignedOut} onError={setNotice} />
      <div className="min-h-0 flex-1"><Outlet /></div>
      <StatusBar session={session} refreshedAt={refreshedAt} onRefreshDue={refresh} />
      {notice && (
        <div role="status" className="fixed right-4 bottom-10 z-50 rounded-md border bg-popover px-4 py-2.5 shadow-menu">{notice}</div>
      )}
    </div>
  )
}
