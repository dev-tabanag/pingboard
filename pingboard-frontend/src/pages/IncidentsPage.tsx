import { useState } from 'react'
import { Link, useSearchParams } from 'react-router'
import { X } from 'lucide-react'

import IncidentStatusPill from '@/components/incident-status-pill'
import LikelyCause from '@/components/likely-cause'
import PageHeader from '@/components/page-header'
import SegmentedControl from '@/components/segmented-control'
import { Button } from '@/components/ui/button'
import { useIncidentsQuery } from '@/hooks/use-incidents'
import { useMonitorsQuery } from '@/hooks/use-monitors'
import { useWorkspace } from '@/hooks/use-workspace'
import { getErrorMessage } from '@/lib/api-error'
import { formatDateTime, formatDuration, formatTimeAgo } from '@/lib/format'
import { CHECK_ERROR_LABELS, type IncidentStatusFilter, type WorkspaceIncident } from '@/types/incident'

// How many incidents one "Show more" adds.
const PAGE_SIZE = 25

const EMPTY_TEXT: Record<IncidentStatusFilter, string> = {
  All: 'No incidents yet. When a monitor goes down, it shows up here.',
  Ongoing: 'No ongoing incidents. Everything is up.',
  Resolved: 'No resolved incidents.',
}

// A monitor id is a GUID. Anything else in the address bar is ignored instead of being sent to the API.
const GUID = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i

const IncidentCard = ({ incident }: { incident: WorkspaceIncident }) => (
  <li className="rounded-2xl border border-border bg-card p-5 sm:p-6">
    {/* Summary */}
    <div className="flex flex-wrap items-start justify-between gap-x-4 gap-y-2">
      <div className="min-w-0">
        <div className="flex flex-wrap items-center gap-2.5">
          <Link to={`/incidents/${incident.id}`} className="font-semibold hover:underline">
            {incident.monitorName}
          </Link>
          <IncidentStatusPill isOngoing={incident.isOngoing} />
        </div>
        <p className="mt-1.5 text-sm text-muted-foreground">
          {CHECK_ERROR_LABELS[incident.errorType]}
          {incident.errorMessage && ` · ${incident.errorMessage}`}
        </p>
      </div>

      <div className="text-sm text-muted-foreground sm:text-right">
        <p title={formatDateTime(incident.startedAt)}>Started {formatTimeAgo(incident.startedAt)}</p>
        <p>
          {incident.isOngoing
            ? `Down for ${formatDuration(incident.durationSeconds)}`
            : `Lasted ${formatDuration(incident.durationSeconds)}`}
        </p>
      </div>
    </div>

    {/* Suspected deploy: only when there is one. The details page explains why there may be none. */}
    {incident.suspectedDeploy && (
      <div className="mt-4">
        <LikelyCause incident={incident} />
      </div>
    )}

    {/* Links */}
    <div className="mt-4 flex flex-wrap gap-x-5 gap-y-1 text-sm">
      <Link to={`/incidents/${incident.id}`} className="font-medium hover:underline">
        View details
      </Link>
      <Link to={`/monitors/${incident.monitorId}`} className="text-muted-foreground hover:text-foreground hover:underline">
        View monitor
      </Link>
    </div>
  </li>
)

const IncidentsPage = () => {
  const { activeWorkspace } = useWorkspace()
  const workspaceId = activeWorkspace?.id ?? ''

  // `?monitor=<id>` shows the incidents of one monitor (the monitor page links here).
  const [searchParams, setSearchParams] = useSearchParams()
  const monitorParam = searchParams.get('monitor')
  const monitorId = monitorParam && GUID.test(monitorParam) ? monitorParam : undefined

  const [filter, setFilter] = useState<IncidentStatusFilter>('All')
  const [limit, setLimit] = useState<number>(PAGE_SIZE)

  const incidents = useIncidentsQuery(workspaceId, { status: filter, monitorId, limit })
  const monitors = useMonitorsQuery(workspaceId)

  if (!activeWorkspace) return null

  const list = incidents.data
  const monitorName = monitors.data?.find((monitor) => monitor.id === monitorId)?.name

  const changeFilter = (next: IncidentStatusFilter) => {
    setFilter(next)
    setLimit(PAGE_SIZE)
  }

  const clearMonitor = () => {
    setSearchParams({})
    setLimit(PAGE_SIZE)
  }

  return (
    <div className="mx-auto max-w-5xl">
      <PageHeader
        title="Incidents"
        description="What went down, how long it lasted, and the deploy that most likely caused it."
      />

      {/* Filters */}
      <div className="mb-4 flex flex-wrap items-center gap-3">
        <SegmentedControl
          label="Filter incidents"
          value={filter}
          onChange={changeFilter}
          options={[
            { value: 'All', label: 'All' },
            // The count is for the whole workspace, so it is left out while a single monitor is shown.
            { value: 'Ongoing', label: 'Ongoing', count: monitorId ? undefined : list?.ongoingCount },
            { value: 'Resolved', label: 'Resolved' },
          ]}
        />

        {monitorId && (
          <Button type="button" variant="outline" size="sm" onClick={clearMonitor} className="gap-1.5">
            {monitorName ?? 'One monitor'}
            <X aria-hidden className="size-3.5" />
            <span className="sr-only">Show incidents of all monitors</span>
          </Button>
        )}
      </div>

      {/* Error */}
      {incidents.isError && (
        <p role="alert" className="mb-4 text-sm text-destructive">
          {getErrorMessage(incidents.error)}
        </p>
      )}

      {/* List */}
      {incidents.isLoading && <p className="text-sm text-muted-foreground">Loading…</p>}

      {list && list.items.length === 0 && (
        <p className="rounded-2xl border border-dashed border-border px-6 py-12 text-center text-muted-foreground">
          {EMPTY_TEXT[filter]}
        </p>
      )}

      {list && list.items.length > 0 && (
        <>
          <ul className="grid gap-4">
            {list.items.map((incident) => (
              <IncidentCard key={incident.id} incident={incident} />
            ))}
          </ul>

          <div className="mt-5 flex flex-col items-center gap-2 text-sm text-muted-foreground">
            <p>
              Showing {list.items.length} of {list.total}
            </p>
            {list.items.length < list.total && (
              <Button
                type="button"
                variant="outline"
                disabled={incidents.isFetching}
                onClick={() => setLimit((current) => current + PAGE_SIZE)}
              >
                Show more
              </Button>
            )}
          </div>
        </>
      )}
    </div>
  )
}

export default IncidentsPage
