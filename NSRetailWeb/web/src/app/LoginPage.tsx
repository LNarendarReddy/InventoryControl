import { useMutation } from '@tanstack/react-query'
import { Brand } from '@/components/Brand'
import { ErrorText } from '@/components/States'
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
    <main className="grid h-full place-items-center overflow-y-auto p-4">
      <form
        className="w-full max-w-sm rounded-xl border bg-card p-6 shadow-modal md:p-8"
        onSubmit={(event) => { event.preventDefault(); login.mutate(new FormData(event.currentTarget)) }}
      >
        <Brand className="mb-6" />
        <h1 className="type-page">Sign in</h1>
        <p className="mb-6 text-muted-foreground">Use your Warehouse user name.</p>
        <div className="mb-4 grid gap-1">
          <Label htmlFor="userName">User name</Label>
          <Input className="h-11" id="userName" name="userName" autoComplete="username" autoFocus required />
        </div>
        <div className="mb-5 grid gap-1">
          <Label htmlFor="password">Password</Label>
          <Input className="h-11" id="password" name="password" type="password" autoComplete="current-password" required />
        </div>
        {login.isError && <ErrorText className="mb-4">{messageOf(login.error)}</ErrorText>}
        <Button size="lg" className="w-full" busy={login.isPending}>Sign in</Button>
        <p className="mt-5 text-xs text-muted-foreground">Version {__APP_VERSION__}</p>
      </form>
    </main>
  )
}
