import type { ReactNode } from 'react'
import { ErrorText } from '@/components/States'
import { Button } from '@/components/ui/button'
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from '@/components/ui/dialog'

interface Props {
  title: string
  text: ReactNode
  error?: string
  onClose: () => void
  children: ReactNode
}

/** A question with its answers as buttons. */
export function Confirm({ title, text, error, onClose, children }: Props) {
  return (
    <Dialog open onOpenChange={(open) => !open && onClose()}>
      <DialogContent className="sm:max-w-md">
        <DialogHeader>
          <DialogTitle>{title}</DialogTitle>
          <DialogDescription>{text}</DialogDescription>
        </DialogHeader>
        {error && <ErrorText>{error}</ErrorText>}
        <DialogFooter>
          <Button variant="outline" onClick={onClose}>Cancel</Button>
          {children}
        </DialogFooter>
      </DialogContent>
    </Dialog>
  )
}
