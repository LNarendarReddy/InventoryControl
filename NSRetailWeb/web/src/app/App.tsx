import { useQueryClient } from '@tanstack/react-query'
import { Loader2 } from 'lucide-react'
import { Suspense, useEffect, useState } from 'react'
import { Navigate, Route, Routes } from 'react-router'
import { Button } from '@/components/ui/button'
import { ApiError, messageOf } from '@/lib/api'
import { clearReportSessions } from '@/modules/reports/report-session'
import { ChangePasswordForm } from './ChangePassword'
import { LoginPage } from './LoginPage'
import { webModules } from './modules'
import { useSession } from './session'
import { AppShell } from './shell/AppShell'

const Waiting = () => (
  <div className="grid h-full place-items-center text-muted-foreground">
    <Loader2 className="size-6 animate-spin" aria-label="Loading" />
  </div>
)

export function App() {
  const queryClient = useQueryClient()
  const session = useSession()
  const [signedOut, setSignedOut] = useState(false)

  useEffect(() => {
    const end = () => { clearReportSessions(); setSignedOut(true) }
    window.addEventListener('session-ended', end)
    return () => window.removeEventListener('session-ended', end)
  }, [])

  // Another user may have signed in, so nothing from the previous one is kept.
  const reload = async () => {
    queryClient.removeQueries({ predicate: (query) => query.queryKey[0] !== 'session' })
    await queryClient.resetQueries({ queryKey: ['session'] })
    setSignedOut(false)
  }

  const status = session.error instanceof ApiError ? session.error.status : undefined
  if (signedOut || status === 401) return <LoginPage onSignedIn={reload} />
  if (session.isPending) return <Waiting />
  if (status === 403)
    return (
      <main className="grid h-full place-items-center p-4">
        <div className="w-full max-w-sm rounded-xl border bg-card p-6 shadow-sm">
          <h1 className="mb-1 text-lg font-semibold">Change your password</h1>
          <p className="mb-4 text-muted-foreground">You signed in with a one-time password. Choose a new one to continue.</p>
          <ChangePasswordForm onDone={reload} />
        </div>
      </main>
    )
  if (!session.data)
    return (
      <main className="grid h-full place-items-center p-4 text-center">
        <div>
          <p className="mb-3">{messageOf(session.error)}</p>
          <Button onClick={() => session.refetch()}>Try again</Button>
        </div>
      </main>
    )

  const open = session.data.modules.filter((module) => webModules[module.id])
  return (
    <Routes>
      <Route element={<AppShell session={session.data} onSignedOut={() => { clearReportSessions(); setSignedOut(true) }} />}>
        {open.map(({ id }) => {
          const Module = webModules[id]
          return <Route key={id} path={`${id}/*`} element={<Suspense fallback={<Waiting />}><Module /></Suspense>} />
        })}
        <Route path="*" element={open.length > 0 ? <Navigate to={`/${open[0].id}`} replace /> : (
          <p className="p-8 text-muted-foreground">You do not have access to any module on the web yet. Ask your administrator.</p>
        )} />
      </Route>
    </Routes>
  )
}
