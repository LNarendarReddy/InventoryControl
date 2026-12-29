import { useCallback, useRef, useState } from 'react'
import { Confirm } from '@/components/Confirm'
import { Button } from '@/components/ui/button'

/** Asks before another record is opened while the changes of the present one are not saved. */
export function useSwitch() {
  const changed = useRef(false)
  const [next, setNext] = useState<{ name: string; go: () => void }>()
  const setChanged = useCallback((value: boolean) => { changed.current = value }, [])
  const change = (name: string, go: () => void) => (changed.current ? setNext({ name, go }) : go())
  const question = next && (
    <Confirm title="Changes are not saved" text={`Open ${next.name} without saving the changes you made?`} onClose={() => setNext(undefined)}>
      <Button variant="destructive" onClick={() => { next.go(); setNext(undefined) }}>Discard changes</Button>
    </Confirm>
  )
  return { change, setChanged, question }
}
