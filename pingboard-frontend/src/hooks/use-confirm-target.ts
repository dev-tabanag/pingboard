import { useCallback, useState } from 'react'

// State for one <ConfirmDialog>: which thing is being confirmed, whether the dialog is open, and the last error.
//
//   const removeDialog = useConfirmTarget<Member>()
//   <Button onClick={() => removeDialog.ask(member)}>Remove</Button>
//   {removeDialog.target && (
//     <ConfirmDialog open={removeDialog.open} onOpenChange={removeDialog.onOpenChange} error={removeDialog.error} ... />
//   )}
//
// `target` stays set after the dialog closes, so its text does not go blank while the closing animation plays.
export function useConfirmTarget<T>() {
  const [target, setTarget] = useState<T | null>(null)
  const [open, setOpen] = useState<boolean>(false)
  const [error, setError] = useState<string | null>(null)

  const ask = useCallback((value: T) => {
    setTarget(value)
    setError(null)
    setOpen(true)
  }, [])

  const close = useCallback(() => setOpen(false), [])

  return { target, open, error, setError, ask, close, onOpenChange: setOpen }
}
