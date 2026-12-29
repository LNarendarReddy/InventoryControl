import { useMutation } from '@tanstack/react-query'
import { ErrorText } from '@/components/States'
import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { Label } from '@/components/ui/label'
import { messageOf, post } from '@/lib/api'

export function ChangePasswordForm({ onDone }: { onDone: () => void }) {
  const change = useMutation({
    mutationFn: async (form: FormData) => {
      if (form.get('newPassword') !== form.get('confirm')) throw new Error('Both passwords should be the same.')
      await post('/auth/password', { oldPassword: form.get('oldPassword'), newPassword: form.get('newPassword') })
    },
    onSuccess: onDone,
  })
  const field = (name: string, label: string, autoComplete: string) => (
    <div className="grid gap-1">
      <Label htmlFor={name}>{label}</Label>
      <Input id={name} name={name} type="password" autoComplete={autoComplete} required />
    </div>
  )
  return (
    <form className="grid gap-4" onSubmit={(event) => { event.preventDefault(); change.mutate(new FormData(event.currentTarget)) }}>
      {field('oldPassword', 'Old password', 'current-password')}
      {field('newPassword', 'New password', 'new-password')}
      {field('confirm', 'Confirm new password', 'new-password')}
      <p className="text-xs text-muted-foreground">This also changes the password for the Windows app.</p>
      {change.isError && <ErrorText>{messageOf(change.error)}</ErrorText>}
      <Button busy={change.isPending}>Save</Button>
    </form>
  )
}
