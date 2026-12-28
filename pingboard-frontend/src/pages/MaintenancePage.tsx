import { useState } from 'react'
import { Wrench } from 'lucide-react'

import ConfirmDialog from '@/components/confirm-dialog'
import NativeSelect from '@/components/native-select'
import PageHeader from '@/components/page-header'
import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { Label } from '@/components/ui/label'
import { useConfirmTarget } from '@/hooks/use-confirm-target'
import { useCreateMaintenance, useDeleteMaintenance, useMaintenanceQuery } from '@/hooks/use-maintenance'
import { useMonitorsQuery } from '@/hooks/use-monitors'
import { useWorkspace } from '@/hooks/use-workspace'
import { getErrorMessage } from '@/lib/api-error'
import { formatDateTime } from '@/lib/format'
import type { MaintenanceStatus, MaintenanceWindow } from '@/types/maintenance'

// The value of <input type="datetime-local"> for a date, in the browser's own time zone: "2026-03-10T14:30".
const toLocalInput = (date: Date) => {
  const shifted = new Date(date.getTime() - date.getTimezoneOffset() * 60_000)
  return shifted.toISOString().slice(0, 16)
}

const STATUS_STYLE: Record<MaintenanceStatus, string> = {
  Active: 'bg-up/10 text-up',
  Upcoming: 'bg-muted text-muted-foreground',
  Finished: 'bg-muted text-muted-foreground',
}

const MaintenancePage = () => {
  const { activeWorkspace: workspace } = useWorkspace()
  const workspaceId = workspace?.id ?? ''
  const canManage = workspace?.role === 'Owner' || workspace?.role === 'Admin'

  const windows = useMaintenanceQuery(workspaceId)
  const monitors = useMonitorsQuery(workspaceId)
  const create = useCreateMaintenance(workspaceId)
  const remove = useDeleteMaintenance(workspaceId)
  const dialog = useConfirmTarget<MaintenanceWindow>()

  const [error, setError] = useState<string | null>(null)
  // Defaults: from now for one hour. Computed once when the page opens.
  const [defaults] = useState(() => ({ start: toLocalInput(new Date()), end: toLocalInput(new Date(Date.now() + 3_600_000)) }))

  if (!workspace) return null

  const handleCreate = (event: React.SubmitEvent<HTMLFormElement>) => {
    event.preventDefault()
    const form = event.currentTarget
    const data = new FormData(form)
    setError(null)

    create
      .mutateAsync({
        name: String(data.get('name')).trim(),
        monitorId: String(data.get('monitorId')) || null,
        startsAt: new Date(String(data.get('startsAt'))).toISOString(),
        endsAt: new Date(String(data.get('endsAt'))).toISOString(),
      })
      .then(() => form.reset())
      .catch((caught) => setError(getErrorMessage(caught)))
  }

  const handleDelete = (window: MaintenanceWindow) => {
    remove
      .mutateAsync(window.id)
      .then(() => dialog.close())
      .catch((caught) => dialog.setError(getErrorMessage(caught)))
  }

  return (
    <div className="mx-auto max-w-3xl">
      <PageHeader title="Maintenance" description="Planned work. While it runs, failing checks open no incident and send no alert." />

      {canManage && (
        <section aria-labelledby="plan-maintenance" className="rounded-2xl border border-border bg-card p-5 sm:p-6">
          <h2 id="plan-maintenance" className="font-semibold">
            Plan maintenance
          </h2>

          <form onSubmit={handleCreate} className="mt-4 grid gap-4 sm:grid-cols-2">
            <div className="grid gap-2 sm:col-span-2">
              <Label htmlFor="maintenance-name" className="text-sm font-medium">
                What is happening?
              </Label>
              <Input id="maintenance-name" name="name" required maxLength={200} placeholder="Database upgrade" className="h-11 rounded-xl text-base" />
            </div>
            <div className="grid gap-2 sm:col-span-2">
              <Label htmlFor="maintenance-monitor" className="text-sm font-medium">
                Which monitors?
              </Label>
              <NativeSelect id="maintenance-monitor" name="monitorId" defaultValue="">
                <option value="">All monitors</option>
                {monitors.data?.map((monitor) => (
                  <option key={monitor.id} value={monitor.id}>
                    {monitor.name}
                  </option>
                ))}
              </NativeSelect>
            </div>
            <div className="grid gap-2">
              <Label htmlFor="maintenance-start" className="text-sm font-medium">
                Starts
              </Label>
              <Input id="maintenance-start" name="startsAt" type="datetime-local" required defaultValue={defaults.start} className="h-11 rounded-xl text-base" />
            </div>
            <div className="grid gap-2">
              <Label htmlFor="maintenance-end" className="text-sm font-medium">
                Ends
              </Label>
              <Input id="maintenance-end" name="endsAt" type="datetime-local" required defaultValue={defaults.end} className="h-11 rounded-xl text-base" />
            </div>
            <div className="sm:col-span-2">
              <Button type="submit" disabled={create.isPending} className="h-11 rounded-xl px-5 text-base font-medium">
                {create.isPending ? 'Saving…' : 'Plan maintenance'}
              </Button>
            </div>
          </form>

          {error && (
            <p role="alert" className="mt-4 rounded-xl border border-destructive/30 bg-destructive/10 px-3 py-2 text-sm text-destructive">
              {error}
            </p>
          )}
        </section>
      )}

      <section aria-labelledby="maintenance-list" className="mt-8">
        <h2 id="maintenance-list" className="mb-3 font-semibold">
          Planned and recent
        </h2>

        {windows.isPending && (
          <p role="status" className="text-sm text-muted-foreground">
            Loading…
          </p>
        )}
        {windows.isError && (
          <p role="alert" className="text-sm text-destructive">
            {getErrorMessage(windows.error)}
          </p>
        )}
        {windows.data?.length === 0 && (
          <p className="rounded-2xl border border-border bg-card px-5 py-8 text-center text-sm text-muted-foreground">No maintenance planned.</p>
        )}

        <ul className="grid gap-3">
          {windows.data?.map((window) => (
            <li key={window.id} className="flex flex-wrap items-center justify-between gap-3 rounded-2xl border border-border bg-card px-5 py-4">
              <div className="flex items-start gap-3">
                <Wrench aria-hidden className="mt-0.5 size-4 shrink-0 text-muted-foreground" />
                <div>
                  <p className="font-medium">{window.name}</p>
                  <p className="text-sm text-muted-foreground">
                    {formatDateTime(window.startsAt)} to {formatDateTime(window.endsAt)} · {window.monitorName ?? 'All monitors'}
                  </p>
                </div>
              </div>
              <div className="flex items-center gap-2">
                <span className={`rounded-full px-2 py-0.5 text-xs font-medium ${STATUS_STYLE[window.status]}`}>{window.status}</span>
                {canManage && window.status !== 'Finished' && (
                  <Button type="button" variant="outline" onClick={() => dialog.ask(window)} className="h-9 rounded-lg px-3 text-sm">
                    {window.status === 'Active' ? 'End now' : 'Cancel'}
                  </Button>
                )}
              </div>
            </li>
          ))}
        </ul>
      </section>

      {dialog.target && (
        <ConfirmDialog
          open={dialog.open}
          onOpenChange={dialog.onOpenChange}
          title={dialog.target.status === 'Active' ? 'End this maintenance now?' : 'Cancel this maintenance?'}
          description={
            dialog.target.status === 'Active'
              ? 'Failing checks count again from now on, and can open incidents and send alerts.'
              : `"${dialog.target.name}" will not happen as planned. Failing checks will count as usual.`
          }
          confirmLabel={dialog.target.status === 'Active' ? 'End maintenance' : 'Cancel maintenance'}
          variant="destructive"
          isPending={remove.isPending}
          error={dialog.error}
          onConfirm={() => handleDelete(dialog.target!)}
        />
      )}
    </div>
  )
}

export default MaintenancePage
