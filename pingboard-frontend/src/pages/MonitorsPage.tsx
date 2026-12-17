import { useState } from 'react'
import { Link } from 'react-router'
import { Pause, Pencil, Play, Plus, Search, Trash2 } from 'lucide-react'

import ConfirmDialog from '@/components/confirm-dialog'
import MonitorForm from '@/components/monitor-form'
import PageHeader from '@/components/page-header'
import SegmentedControl from '@/components/segmented-control'
import StatusChip from '@/components/status-chip'
import { Button } from '@/components/ui/button'
import { Drawer, DrawerContent, DrawerDescription, DrawerHeader, DrawerTitle } from '@/components/ui/drawer'
import { Input } from '@/components/ui/input'
import { useConfirmTarget } from '@/hooks/use-confirm-target'
import {
  useCreateMonitor,
  useDeleteMonitor,
  useMonitorsQuery,
  useSetMonitorActive,
  useUpdateMonitor,
} from '@/hooks/use-monitors'
import { useWorkspace } from '@/hooks/use-workspace'
import { getErrorMessage } from '@/lib/api-error'
import { formatInterval, formatTimeAgo } from '@/lib/format'
import type { MonitorRequest, MonitorStatus, WorkspaceMonitor } from '@/types/monitor'

type Filter = 'all' | 'up' | 'down'

// The API sends "Up"; the shared status mapping uses "up".
const toStatus = (monitor: WorkspaceMonitor) => monitor.currentStatus.toLowerCase() as MonitorStatus

const MonitorsPage = () => {
  const { activeWorkspace: workspace } = useWorkspace()

  const workspaceId = workspace?.id ?? ''
  // Owners and Admins change monitors; Members only look.
  const canManage = workspace?.role === 'Owner' || workspace?.role === 'Admin'

  const monitors = useMonitorsQuery(workspaceId)
  const createMonitor = useCreateMonitor(workspaceId)
  const updateMonitor = useUpdateMonitor(workspaceId)
  const deleteMonitor = useDeleteMonitor(workspaceId)
  const setActive = useSetMonitorActive(workspaceId)

  const deleteDialog = useConfirmTarget<WorkspaceMonitor>()

  const [filter, setFilter] = useState<Filter>('all')
  const [query, setQuery] = useState<string>('')
  const [actionError, setActionError] = useState<string | null>(null)

  // The add/edit drawer. `editing` stays set while it closes; `formKey` gives the form fresh state each time it opens.
  const [isFormOpen, setIsFormOpen] = useState<boolean>(false)
  const [editing, setEditing] = useState<WorkspaceMonitor | undefined>(undefined)
  const [formKey, setFormKey] = useState<number>(0)
  const [formError, setFormError] = useState<string | null>(null)

  if (!workspace) return null

  const list = monitors.data ?? []
  const isAtLimit = list.length >= workspace.maxMonitors
  const upCount = list.filter((monitor) => monitor.isActive && monitor.currentStatus === 'Up').length
  const downCount = list.filter((monitor) => monitor.isActive && monitor.currentStatus === 'Down').length

  const visibleMonitors = list.filter((monitor) => {
    const matchesFilter =
      filter === 'all' ||
      (monitor.isActive && monitor.currentStatus === (filter === 'up' ? 'Up' : 'Down'))
    const text = `${monitor.name} ${monitor.url}`.toLowerCase()
    return matchesFilter && text.includes(query.trim().toLowerCase())
  })

  const openForm = (monitor?: WorkspaceMonitor) => {
    setEditing(monitor)
    setFormError(null)
    setFormKey((key) => key + 1)
    setIsFormOpen(true)
  }

  const handleSubmit = (request: MonitorRequest) => {
    setFormError(null)

    const saving = editing
      ? updateMonitor.mutateAsync({ monitorId: editing.id, request })
      : createMonitor.mutateAsync(request)

    saving.then(() => setIsFormOpen(false)).catch((caught) => setFormError(getErrorMessage(caught)))
  }

  const handleToggle = (monitor: WorkspaceMonitor) => {
    setActionError(null)
    setActive
      .mutateAsync({ monitorId: monitor.id, isActive: !monitor.isActive })
      .catch((caught) => setActionError(getErrorMessage(caught)))
  }

  const handleDelete = (monitor: WorkspaceMonitor) => {
    deleteMonitor
      .mutateAsync(monitor.id)
      .then(() => deleteDialog.close())
      .catch((caught) => deleteDialog.setError(getErrorMessage(caught)))
  }

  return (
    <div className="mx-auto max-w-5xl">
      <PageHeader
        title="Monitors"
        description={
          monitors.data
            ? `Every website and API PingBoard is watching. ${list.length} of ${workspace.maxMonitors} used on the ${workspace.planName} plan.`
            : 'Every website and API PingBoard is watching.'
        }
        actions={
          canManage && (
            <Button
              type="button"
              disabled={isAtLimit}
              onClick={() => openForm()}
              className="h-10 gap-2 rounded-xl px-4"
            >
              <Plus />
              Add monitor
            </Button>
          )
        }
      />

      {canManage && isAtLimit && monitors.data && (
        <p className="mb-6 rounded-xl border border-border bg-muted/60 px-4 py-3 text-sm text-muted-foreground">
          You’ve used all {workspace.maxMonitors} monitors on the {workspace.planName} plan. Delete one to add another.
        </p>
      )}

      {actionError && (
        <p
          role="alert"
          className="mb-4 rounded-xl border border-destructive/30 bg-destructive/10 px-3 py-2 text-sm text-destructive"
        >
          {actionError}
        </p>
      )}

      {monitors.isLoading && <p className="text-sm text-muted-foreground">Loading monitors…</p>}
      {monitors.isError && (
        <p role="alert" className="text-sm text-destructive">
          {getErrorMessage(monitors.error)}
        </p>
      )}

      {monitors.data && list.length === 0 && (
        <div className="rounded-2xl border border-dashed border-border px-6 py-14 text-center">
          <p className="font-medium">No monitors yet</p>
          <p className="mx-auto mt-1 max-w-sm text-sm text-muted-foreground">
            {canManage
              ? 'Add a website or API and PingBoard will watch it for you.'
              : 'An owner or admin can add the first monitor.'}
          </p>
          {canManage && (
            <Button type="button" onClick={() => openForm()} className="mt-5 h-11 gap-2 rounded-xl px-5 text-base">
              <Plus />
              Add your first monitor
            </Button>
          )}
        </div>
      )}

      {monitors.data && list.length > 0 && (
        <>
          {/* Filters */}
          <div className="mb-4 flex flex-col gap-3 sm:flex-row sm:items-center sm:justify-between">
            <SegmentedControl
              label="Filter by status"
              value={filter}
              onChange={setFilter}
              options={[
                { value: 'all', label: 'All', count: list.length },
                { value: 'up', label: 'Up', count: upCount },
                { value: 'down', label: 'Down', count: downCount },
              ]}
            />

            <div className="relative sm:w-64">
              <Search aria-hidden className="absolute left-3 top-1/2 size-4 -translate-y-1/2 text-muted-foreground" />
              <Input
                type="search"
                value={query}
                onChange={(e) => setQuery(e.target.value)}
                placeholder="Search monitors"
                aria-label="Search monitors"
                className="h-10 rounded-xl pl-9 text-base"
              />
            </div>
          </div>

          {/* List */}
          {visibleMonitors.length === 0 ? (
            <p className="rounded-2xl border border-dashed border-border px-6 py-12 text-center text-muted-foreground">
              No monitors match your filters.
            </p>
          ) : (
            <ul className="divide-y divide-border overflow-hidden rounded-2xl border border-border bg-card">
              {visibleMonitors.map((monitor) => (
                <li
                  key={monitor.id}
                  className="flex flex-col gap-3 px-5 py-4 sm:flex-row sm:items-center sm:justify-between"
                >
                  <div className="min-w-0">
                    <div className="flex items-center gap-3">
                      <Link to={`/monitors/${monitor.id}`} className="truncate font-medium hover:underline">
                        {monitor.name}
                      </Link>
                      {monitor.isActive ? (
                        <StatusChip status={toStatus(monitor)} />
                      ) : (
                        <span className="rounded-md bg-muted px-2 py-0.5 text-xs font-medium text-muted-foreground">
                          Paused
                        </span>
                      )}
                    </div>
                    <p className="truncate text-sm text-muted-foreground">{monitor.url}</p>
                    <p className="mt-1 text-xs text-muted-foreground">
                      {monitor.method.toUpperCase()} · every {formatInterval(monitor.intervalSeconds)} ·{' '}
                      {monitor.lastCheckedAt ? `checked ${formatTimeAgo(monitor.lastCheckedAt)}` : 'not checked yet'}
                      {monitor.lastStatusCode !== null && ` · ${monitor.lastStatusCode}`}
                      {monitor.lastResponseTimeMs !== null && ` · ${monitor.lastResponseTimeMs} ms`}
                    </p>
                    {monitor.isActive && monitor.currentStatus === 'Down' && monitor.lastErrorMessage && (
                      <p className="mt-1 text-xs text-down">{monitor.lastErrorMessage}</p>
                    )}
                  </div>

                  {canManage && (
                    <div className="flex items-center gap-1 self-start sm:self-auto">
                      <Button
                        type="button"
                        variant="ghost"
                        disabled={setActive.isPending}
                        onClick={() => handleToggle(monitor)}
                        aria-label={`${monitor.isActive ? 'Pause' : 'Resume'} ${monitor.name}`}
                        className="h-9 gap-2 px-3 text-muted-foreground"
                      >
                        {monitor.isActive ? <Pause /> : <Play />}
                        {monitor.isActive ? 'Pause' : 'Resume'}
                      </Button>
                      <Button
                        type="button"
                        variant="ghost"
                        onClick={() => openForm(monitor)}
                        aria-label={`Edit ${monitor.name}`}
                        className="size-9 p-0 text-muted-foreground"
                      >
                        <Pencil />
                      </Button>
                      <Button
                        type="button"
                        variant="ghost"
                        onClick={() => deleteDialog.ask(monitor)}
                        aria-label={`Delete ${monitor.name}`}
                        className="size-9 p-0 text-muted-foreground hover:text-destructive"
                      >
                        <Trash2 />
                      </Button>
                    </div>
                  )}
                </li>
              ))}
            </ul>
          )}
        </>
      )}

      {/* Add / edit monitor */}
      <Drawer open={isFormOpen} onOpenChange={setIsFormOpen} swipeDirection="right">
        <DrawerContent>
          <DrawerHeader className="p-6 pb-2">
            <DrawerTitle className="text-lg">{editing ? 'Edit monitor' : 'Add monitor'}</DrawerTitle>
            <DrawerDescription>
              {editing
                ? 'Changes apply from the next check.'
                : 'PingBoard starts checking the URL as soon as it’s saved.'}
            </DrawerDescription>
          </DrawerHeader>

          <MonitorForm
            key={formKey}
            monitor={editing}
            minIntervalSeconds={workspace.minIntervalSeconds}
            isSubmitting={createMonitor.isPending || updateMonitor.isPending}
            error={formError}
            onSubmit={handleSubmit}
            onCancel={() => setIsFormOpen(false)}
          />
        </DrawerContent>
      </Drawer>

      {/* Confirmations */}
      {deleteDialog.target && (
        <ConfirmDialog
          open={deleteDialog.open}
          onOpenChange={deleteDialog.onOpenChange}
          title={`Delete ${deleteDialog.target.name}?`}
          description="This stops monitoring it and permanently deletes its check history and incidents. It can’t be undone. To stop checks but keep the history, pause it instead."
          confirmLabel="Delete monitor"
          variant="destructive"
          isPending={deleteMonitor.isPending}
          error={deleteDialog.error}
          onConfirm={() => handleDelete(deleteDialog.target!)}
        />
      )}
    </div>
  )
}

export default MonitorsPage
