import { useQueryClient } from '@tanstack/react-query'
import { CalendarRange, Info, KeyRound, LogOut, Moon, RefreshCw, Store, Sun, type LucideIcon } from 'lucide-react'
import { useState, type ComponentProps } from 'react'
import { NavLink } from 'react-router'
import { buildNotes } from '@/app/build-info'
import { ChangePasswordForm } from '@/app/ChangePassword'
import { webModules } from '@/app/modules'
import type { Session } from '@/app/session'
import { toggleTheme, useTheme } from '@/app/theme'
import { Dialog, DialogContent, DialogDescription, DialogHeader, DialogTitle } from '@/components/ui/dialog'
import {
  DropdownMenu, DropdownMenuContent, DropdownMenuLabel, DropdownMenuRadioGroup, DropdownMenuRadioItem, DropdownMenuTrigger,
} from '@/components/ui/dropdown-menu'
import { messageOf, post } from '@/lib/api'
import { cn } from '@/lib/utils'
import { clearReportSessions } from '@/modules/reports/report-session'

interface Props {
  session: Session
  refreshing: boolean
  onRefresh: () => void
  onSignedOut: () => void
  onError: (message: string) => void
}

export function Header({ session, refreshing, onRefresh, onSignedOut, onError }: Props) {
  const queryClient = useQueryClient()
  const theme = useTheme()
  const [dialog, setDialog] = useState<'build' | 'password'>()

  const signOut = async () => {
    try {
      await post('/auth/logout')
      onSignedOut()
    } catch (error) {
      onError(messageOf(error))
    }
  }
  const changeYear = async (database: string) => {
    try {
      await post('/app/year', { database })
      clearReportSessions()
      await queryClient.invalidateQueries()
    } catch (error) {
      onError(messageOf(error))
    }
  }

  return (
    <header className="flex h-13 shrink-0 items-stretch gap-1 bg-chrome px-3 text-chrome-foreground">
      <div className="mr-3 flex shrink-0 items-center gap-2 text-[15px] font-semibold">
        <span className="grid size-7 place-items-center rounded-md bg-[oklch(0.55_0.21_27)] text-white"><Store className="size-4" /></span>
        <span className="max-sm:hidden">Victory Bazars</span>
      </div>
      <nav aria-label="Modules" className="flex min-w-0 flex-1 items-stretch overflow-x-auto">
        {session.modules.map(({ id, title }) => webModules[id] ? (
          <NavLink
            key={id}
            to={`/${id}`}
            className={({ isActive }) => cn('flex items-center border-b-2 border-transparent px-3 whitespace-nowrap hover:bg-chrome-active',
              isActive && 'border-chrome-foreground bg-chrome-active font-medium')}
          >
            {title}
          </NavLink>
        ) : (
          <span
            key={id}
            aria-disabled="true"
            title={`${title} is not on the web yet. Use the Windows app.`}
            className="flex cursor-default items-center border-b-2 border-transparent px-3 whitespace-nowrap text-chrome-muted/70 max-lg:hidden"
          >
            {title}
          </span>
        ))}
      </nav>
      <div className="flex shrink-0 items-center">
        <Action icon={RefreshCw} label="Refresh Data" onClick={onRefresh} disabled={refreshing} spin={refreshing} />
        <Action icon={Info} label="Build info" onClick={() => setDialog('build')} />
        <Action icon={KeyRound} label="Change Password" onClick={() => setDialog('password')} />
        <DropdownMenu>
          <DropdownMenuTrigger asChild><Action icon={CalendarRange} label="Change Fin. year" /></DropdownMenuTrigger>
          <DropdownMenuContent align="end">
            <DropdownMenuLabel>Financial year</DropdownMenuLabel>
            <DropdownMenuRadioGroup value={session.database} onValueChange={changeYear}>
              {session.years.map((year) => (
                <DropdownMenuRadioItem key={year.database} value={year.database}>{year.title}</DropdownMenuRadioItem>
              ))}
            </DropdownMenuRadioGroup>
          </DropdownMenuContent>
        </DropdownMenu>
        <Action icon={theme === 'dark' ? Sun : Moon} label={theme === 'dark' ? 'Light look' : 'Dark look'} onClick={toggleTheme} />
        <Action icon={LogOut} label="Log out" onClick={signOut} />
      </div>

      <Dialog open={dialog === 'build'} onOpenChange={(open) => !open && setDialog(undefined)}>
        <DialogContent>
          <DialogHeader>
            <DialogTitle>Build info</DialogTitle>
            <DialogDescription>What changed in each web version.</DialogDescription>
          </DialogHeader>
          <div className="max-h-[60vh] overflow-y-auto">
            {buildNotes.map(({ version, notes }) => (
              <section key={version} className="mb-4">
                <h3 className="mb-1 font-semibold">v{version}</h3>
                <ul className="list-disc space-y-1 pl-5">{notes.map((note) => <li key={note}>{note}</li>)}</ul>
              </section>
            ))}
          </div>
        </DialogContent>
      </Dialog>
      <Dialog open={dialog === 'password'} onOpenChange={(open) => !open && setDialog(undefined)}>
        <DialogContent className="sm:max-w-sm" aria-describedby={undefined}>
          <DialogHeader><DialogTitle>Change Password</DialogTitle></DialogHeader>
          <ChangePasswordForm onDone={() => setDialog(undefined)} />
        </DialogContent>
      </Dialog>
    </header>
  )
}

function Action({ icon: Icon, label, spin, ...props }: { icon: LucideIcon; label: string; spin?: boolean } & ComponentProps<'button'>) {
  return (
    <button
      type="button"
      aria-label={label}
      title={label}
      {...props}
      className="flex h-full flex-col items-center justify-center gap-0.5 px-2.5 text-[11px] whitespace-nowrap text-chrome-muted outline-none hover:bg-chrome-active hover:text-chrome-foreground focus-visible:bg-chrome-active disabled:opacity-60"
    >
      <Icon className={cn('size-4', spin && 'animate-spin')} />
      <span className="max-xl:hidden">{label}</span>
    </button>
  )
}
