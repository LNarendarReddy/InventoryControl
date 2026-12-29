import { useQueryClient } from '@tanstack/react-query'
import { CalendarRange, Info, KeyRound, LogOut, Menu, Moon, RefreshCw, Sun, type LucideIcon } from 'lucide-react'
import { useState, type ComponentProps } from 'react'
import { NavLink, useLocation, useNavigate } from 'react-router'
import { buildNotes } from '@/app/build-info'
import { ChangePasswordForm } from '@/app/ChangePassword'
import { webModules } from '@/app/modules'
import type { Session } from '@/app/session'
import { toggleTheme, useTheme } from '@/app/theme'
import { Brand } from '@/components/Brand'
import { Dialog, DialogContent, DialogDescription, DialogHeader, DialogTitle } from '@/components/ui/dialog'
import {
  DropdownMenu, DropdownMenuContent, DropdownMenuItem, DropdownMenuLabel, DropdownMenuRadioGroup, DropdownMenuRadioItem, DropdownMenuSeparator,
  DropdownMenuTrigger,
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
  const navigate = useNavigate()
  const { pathname } = useLocation()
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

  const themeIcon = theme === 'dark' ? Sun : Moon
  const themeLabel = theme === 'dark' ? 'Light look' : 'Dark look'
  const years = (
    <>
      <DropdownMenuLabel>Financial year</DropdownMenuLabel>
      <DropdownMenuRadioGroup value={session.database} onValueChange={changeYear}>
        {session.years.map((year) => (
          <DropdownMenuRadioItem key={year.database} value={year.database} className="max-lg:py-2.5">{year.title}</DropdownMenuRadioItem>
        ))}
      </DropdownMenuRadioGroup>
    </>
  )

  return (
    <header className="on-chrome flex h-14 shrink-0 items-stretch gap-1 px-4 md:px-6">
      {/* Phones and small screens: one menu instead of the module links and the buttons. */}
      <DropdownMenu>
        <DropdownMenuTrigger asChild>
          <button
            type="button"
            aria-label="Menu"
            className="focus-inset -ml-4 grid w-13 shrink-0 place-items-center hover:bg-chrome-hover data-[state=open]:bg-chrome-hover lg:hidden"
          >
            <Menu className="size-6" />
          </button>
        </DropdownMenuTrigger>
        <DropdownMenuContent align="start" className="w-72 max-w-[calc(100vw-1rem)] lg:hidden">
          {session.modules.map(({ id, title }) => (
            <DropdownMenuItem
              key={id}
              disabled={!webModules[id]}
              onSelect={() => navigate(`/${id}`)}
              className={cn('py-3', pathname.split('/')[1] === id && 'bg-selected font-bold text-selected-foreground focus:bg-selected-hover')}
            >
              {title}
              {!webModules[id] && <span className="ml-auto text-xs">Not on the web yet</span>}
            </DropdownMenuItem>
          ))}
          <DropdownMenuSeparator />
          <MenuAction icon={RefreshCw} label="Refresh Data" onSelect={onRefresh} disabled={refreshing} />
          <MenuAction icon={Info} label="Build info" onSelect={() => setDialog('build')} />
          <MenuAction icon={KeyRound} label="Change Password" onSelect={() => setDialog('password')} />
          <MenuAction icon={themeIcon} label={themeLabel} onSelect={toggleTheme} />
          <DropdownMenuSeparator />
          {years}
          <DropdownMenuSeparator />
          <MenuAction icon={LogOut} label="Log out" onSelect={signOut} />
        </DropdownMenuContent>
      </DropdownMenu>
      <Brand className="mr-4 lg:max-xl:mr-1 lg:max-xl:[&>span:last-child]:sr-only" />
      <nav aria-label="Modules" className="flex min-w-0 flex-1 items-stretch overflow-x-auto max-lg:hidden">
        {session.modules.map(({ id, title }) => webModules[id] ? (
          <NavLink
            key={id}
            to={`/${id}`}
            className={({ isActive }) => cn('focus-inset type-nav flex items-center border-y-4 border-transparent px-2.5 whitespace-nowrap text-chrome-muted hover:bg-chrome-hover hover:text-chrome-foreground 2xl:px-4',
              isActive && 'border-b-chrome-line font-bold text-chrome-foreground')}
          >
            {title}
          </NavLink>
        ) : (
          <span
            key={id}
            aria-disabled="true"
            title={`${title} is not on the web yet. Use the Windows app.`}
            className="type-nav flex cursor-default items-center border-y-4 border-transparent px-2.5 whitespace-nowrap text-chrome-muted/70 2xl:px-4"
          >
            {title}
          </span>
        ))}
      </nav>
      <div className="flex shrink-0 items-center max-lg:hidden">
        <Action icon={RefreshCw} label="Refresh Data" onClick={onRefresh} disabled={refreshing} spin={refreshing} />
        <Action icon={Info} label="Build info" onClick={() => setDialog('build')} />
        <Action icon={KeyRound} label="Change Password" onClick={() => setDialog('password')} />
        <DropdownMenu>
          <DropdownMenuTrigger asChild><Action icon={CalendarRange} label="Change Fin. year" /></DropdownMenuTrigger>
          <DropdownMenuContent align="end">{years}</DropdownMenuContent>
        </DropdownMenu>
        <Action icon={themeIcon} label={themeLabel} onClick={toggleTheme} />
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
                <h3 className="mb-1 font-bold">v{version}</h3>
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
      className="focus-inset flex h-full flex-col items-center justify-center gap-0.5 px-2 text-xs whitespace-nowrap text-chrome-muted hover:bg-chrome-hover hover:text-chrome-foreground data-[state=open]:bg-chrome-hover"
    >
      <Icon className={cn('size-4.5', spin && 'animate-spin')} />
      <span className="max-[84rem]:hidden">{label}</span>
    </button>
  )
}

function MenuAction({ icon: Icon, label, ...props }: { icon: LucideIcon; label: string } & ComponentProps<typeof DropdownMenuItem>) {
  return <DropdownMenuItem {...props} className="py-3"><Icon />{label}</DropdownMenuItem>
}
