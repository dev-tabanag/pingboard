import { useState, type ReactNode } from 'react'

import {
  AlertDialog,
  AlertDialogContent,
  AlertDialogDescription,
  AlertDialogFooter,
  AlertDialogHeader,
  AlertDialogTitle,
} from '@/components/ui/alert-dialog'
import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { Label } from '@/components/ui/label'

type ConfirmDialogProps = {
  open: boolean
  onOpenChange: (open: boolean) => void
  title: string
  // Say what will happen and, if it applies, that it can't be undone.
  description: ReactNode
  confirmLabel: string
  cancelLabel?: string
  // `destructive` for deleting or removing things; `default` for anything else that deserves a second look.
  variant?: 'default' | 'destructive'
  // True while the action runs: the buttons are disabled and the dialog can't be closed.
  isPending?: boolean
  // Shown inside the dialog when the action fails, so the person sees it where they are looking.
  error?: string | null
  // For dangerous actions: the confirm button stays disabled until the person types this text (compared ignoring case).
  requireText?: string
  onConfirm: () => void
}

// A reusable "Are you sure?" modal. It does not run the action itself: the page owns the open state and the
// request, and calls `onOpenChange(false)` when the request succeeds. Pair it with `useConfirmTarget`.
const ConfirmDialog = ({
  open,
  onOpenChange,
  title,
  description,
  confirmLabel,
  cancelLabel = 'Cancel',
  variant = 'default',
  isPending = false,
  error,
  requireText,
  onConfirm,
}: ConfirmDialogProps) => {
  return (
    <AlertDialog
      open={open}
      onOpenChange={(next) => {
        // A request is in flight: closing now would hide its result.
        if (!isPending) onOpenChange(next)
      }}
    >
      <AlertDialogContent>
        {/* The form lives inside the popup, so the typed text resets every time the dialog opens. */}
        <ConfirmForm
          title={title}
          description={description}
          confirmLabel={confirmLabel}
          cancelLabel={cancelLabel}
          variant={variant}
          isPending={isPending}
          error={error}
          requireText={requireText}
          onCancel={() => onOpenChange(false)}
          onConfirm={onConfirm}
        />
      </AlertDialogContent>
    </AlertDialog>
  )
}

type ConfirmFormProps = Omit<ConfirmDialogProps, 'open' | 'onOpenChange' | 'cancelLabel' | 'variant'> & {
  cancelLabel: string
  variant: 'default' | 'destructive'
  onCancel: () => void
}

const ConfirmForm = ({
  title,
  description,
  confirmLabel,
  cancelLabel,
  variant,
  isPending,
  error,
  requireText,
  onCancel,
  onConfirm,
}: ConfirmFormProps) => {
  const [typed, setTyped] = useState<string>('')

  const isMatch = !requireText || typed.trim().toLowerCase() === requireText.trim().toLowerCase()

  const handleSubmit = (event: React.SubmitEvent<HTMLFormElement>) => {
    event.preventDefault()
    if (isMatch && !isPending) onConfirm()
  }

  return (
    <form onSubmit={handleSubmit} className="flex flex-col gap-5">
      {/* Header */}
      <AlertDialogHeader>
        <AlertDialogTitle>{title}</AlertDialogTitle>
        <AlertDialogDescription>{description}</AlertDialogDescription>
      </AlertDialogHeader>

      {/* Type to confirm */}
      {requireText && (
        <div className="grid gap-2">
          <Label htmlFor="confirm-text" className="text-sm font-medium">
            <span>
              Type <span className="font-semibold text-foreground">{requireText}</span> to confirm
            </span>
          </Label>
          <Input
            id="confirm-text"
            value={typed}
            onChange={(event) => setTyped(event.target.value)}
            autoComplete="off"
            autoCapitalize="none"
            autoCorrect="off"
            spellCheck={false}
            disabled={isPending}
            className="h-11 rounded-xl text-base"
          />
        </div>
      )}

      {error && (
        <p
          role="alert"
          className="rounded-xl border border-destructive/30 bg-destructive/10 px-3 py-2 text-sm text-destructive"
        >
          {error}
        </p>
      )}

      {/* Actions */}
      <AlertDialogFooter>
        <Button
          type="button"
          variant="outline"
          disabled={isPending}
          onClick={onCancel}
          className="h-11 rounded-xl px-5 text-base font-medium"
        >
          {cancelLabel}
        </Button>
        <Button
          type="submit"
          variant={variant}
          disabled={!isMatch || isPending}
          className="h-11 rounded-xl px-5 text-base font-medium"
        >
          {isPending ? 'Working…' : confirmLabel}
        </Button>
      </AlertDialogFooter>
    </form>
  )
}

export default ConfirmDialog
