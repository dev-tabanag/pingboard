import { useState } from 'react'

import { AlertDialog, AlertDialogContent, AlertDialogDescription, AlertDialogFooter, AlertDialogHeader, AlertDialogTitle } from '@/components/ui/alert-dialog'
import { Button } from '@/components/ui/button'
import { Label } from '@/components/ui/label'

type PlanChangeDialogProps = {
  open: boolean
  onOpenChange: (open: boolean) => void
  workspaceName: string
  fromPlan: string
  toPlan: string
  isPending: boolean
  error: string | null
  onConfirm: (reason: string) => void
}

// Asks for an optional reason (kept in the audit log) before an admin moves a workspace to another plan.
const PlanChangeDialog = ({ open, onOpenChange, workspaceName, fromPlan, toPlan, isPending, error, onConfirm }: PlanChangeDialogProps) => (
  <AlertDialog
    open={open}
    onOpenChange={(next) => {
      if (!isPending) onOpenChange(next)
    }}
  >
    <AlertDialogContent>
      {/* The form lives inside the popup, so the reason resets every time the dialog opens. */}
      <ReasonForm
        workspaceName={workspaceName}
        fromPlan={fromPlan}
        toPlan={toPlan}
        isPending={isPending}
        error={error}
        onCancel={() => onOpenChange(false)}
        onConfirm={onConfirm}
      />
    </AlertDialogContent>
  </AlertDialog>
)

const ReasonForm = ({ workspaceName, fromPlan, toPlan, isPending, error, onCancel, onConfirm }: Omit<PlanChangeDialogProps, 'open' | 'onOpenChange'> & { onCancel: () => void }) => {
  const [reason, setReason] = useState('')

  return (
    <form
      onSubmit={(event) => {
        event.preventDefault()
        if (!isPending) onConfirm(reason.trim())
      }}
      className="flex flex-col gap-5"
    >
      <AlertDialogHeader>
        <AlertDialogTitle>Change the plan?</AlertDialogTitle>
        <AlertDialogDescription>
          {workspaceName} moves from <strong>{fromPlan}</strong> to <strong>{toPlan}</strong> right away. Its limits change with the plan.
        </AlertDialogDescription>
      </AlertDialogHeader>

      <div className="grid gap-2">
        <Label htmlFor="plan-reason" className="text-sm font-medium">
          Reason (optional, kept in the audit log)
        </Label>
        <textarea
          id="plan-reason"
          value={reason}
          onChange={(event) => setReason(event.target.value)}
          maxLength={500}
          rows={3}
          disabled={isPending}
          className="w-full rounded-xl border border-input bg-transparent px-3 py-2 text-base outline-none placeholder:text-muted-foreground focus-visible:border-ring focus-visible:ring-3 focus-visible:ring-ring/50 dark:bg-input/30"
          placeholder="For example: goodwill for the outage on Friday"
        />
      </div>

      {error && (
        <p role="alert" className="rounded-xl border border-destructive/30 bg-destructive/10 px-3 py-2 text-sm text-destructive">
          {error}
        </p>
      )}

      <AlertDialogFooter>
        <Button type="button" variant="outline" disabled={isPending} onClick={onCancel} className="h-11 rounded-xl px-5 text-base font-medium">
          Cancel
        </Button>
        <Button type="submit" disabled={isPending} className="h-11 rounded-xl px-5 text-base font-medium">
          {isPending ? 'Working…' : 'Change plan'}
        </Button>
      </AlertDialogFooter>
    </form>
  )
}

export default PlanChangeDialog
