import { useMutation } from '@tanstack/react-query'
import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { Label } from '@/components/ui/label'
import { messageOf, post } from '@/lib/api'

export function LoginPage({ onSignedIn }: { onSignedIn: () => Promise<void> }) {
  const login = useMutation({
    mutationFn: async (form: FormData) => {
      await post('/auth/login', { userName: form.get('userName'), password: form.get('password') })
      await onSignedIn()
    },
  })
  return (
    <main className="grid h-full place-items-center bg-chrome p-4">
      <form
        className="w-full max-w-sm rounded-xl bg-card p-7 shadow-xl"
        onSubmit={(event) => { event.preventDefault(); login.mutate(new FormData(event.currentTarget)) }}
      >
        <h1 className="text-xl font-semibold">Victory Bazars</h1>
        <p className="mb-6 text-muted-foreground">Sign in with your Warehouse user name.</p>
        <div className="mb-4 grid gap-1.5">
          <Label htmlFor="userName">User name</Label>
          <Input id="userName" name="userName" autoComplete="username" autoFocus required />
        </div>
        <div className="mb-5 grid gap-1.5">
          <Label htmlFor="password">Password</Label>
          <Input id="password" name="password" type="password" autoComplete="current-password" required />
        </div>
        {login.isError && <p role="alert" className="mb-4 text-destructive">{messageOf(login.error)}</p>}
        <Button className="w-full" disabled={login.isPending}>{login.isPending ? 'Signing in…' : 'Sign in'}</Button>
        <p className="mt-5 text-xs text-muted-foreground">Version {__APP_VERSION__}</p>
      </form>
    </main>
  )
}
