import { Link, useParams } from 'react-router'
import { ArrowLeft } from 'lucide-react'

import CheckRow from '@/components/check-row'
import IncidentStatusPill from '@/components/incident-status-pill'
import LikelyCause from '@/components/likely-cause'
import { useIncidentQuery } from '@/hooks/use-incidents'
import { useWorkspace } from '@/hooks/use-workspace'
import { getErrorMessage } from '@/lib/api-error'
import { formatDateTime, formatDuration } from '@/lib/format'
import { CHECK_ERROR_LABELS } from '@/types/incident'

const Stat = ({ label, value }: { label: string; value: string }) => (
  <div className="rounded-2xl border border-border bg-card px-5 py-4">
    <p className="text-sm text-muted-foreground">{label}</p>
    <p className="mt-1 text-xl font-semibold tracking-tight">{value}</p>
  </div>
)

const BackLink = () => (
  <Link
    to="/incidents"
    className="mb-5 inline-flex items-center gap-1.5 text-sm text-muted-foreground transition-colors hover:text-foreground"
  >
    <ArrowLeft className="size-4" />
    Incidents
  </Link>
)

// One incident: when it started and ended, what failed, the likely cause and the checks recorded meanwhile.
const IncidentDetailPage = () => {
  const { id = '' } = useParams()
  const { activeWorkspace } = useWorkspace()
  const incident = useIncidentQuery(activeWorkspace?.id ?? '', id)

  if (!activeWorkspace) return null

  if (incident.isLoading) {
    return (
      <div className="mx-auto max-w-5xl">
        <BackLink />
        <p className="text-sm text-muted-foreground">Loading…</p>
      </div>
    )
  }

  if (incident.isError || !incident.data) {
    return (
      <div className="mx-auto max-w-5xl">
        <BackLink />
        <p role="alert" className="text-muted-foreground">
          {incident.isError ? getErrorMessage(incident.error) : 'We couldn’t find that incident.'}
        </p>
      </div>
    )
  }

  const data = incident.data

  return (
    <div className="mx-auto max-w-5xl">
      {/* Header */}
      <BackLink />

      <div className="mb-8 flex flex-col gap-3 sm:flex-row sm:items-start sm:justify-between">
        <div className="min-w-0">
          <h1 className="text-3xl font-semibold tracking-tight">{data.monitorName}</h1>
          <p className="mt-2 break-all text-muted-foreground">{data.monitorUrl}</p>
        </div>
        <div className="shrink-0 pt-1">
          <IncidentStatusPill isOngoing={data.isOngoing} />
        </div>
      </div>

      {data.errorMessage && (
        <p
          role="status"
          className="mb-6 rounded-xl border border-destructive/30 bg-destructive/10 px-4 py-3 text-sm text-destructive"
        >
          {data.errorMessage}
        </p>
      )}

      {/* Stats */}
      <div className="grid grid-cols-2 gap-3 lg:grid-cols-4">
        <Stat label="Started" value={formatDateTime(data.startedAt)} />
        <Stat label="Resolved" value={data.resolvedAt ? formatDateTime(data.resolvedAt) : 'Still down'} />
        <Stat label={data.isOngoing ? 'Down for' : 'Lasted'} value={formatDuration(data.durationSeconds)} />
        <Stat label="Error" value={CHECK_ERROR_LABELS[data.errorType]} />
      </div>

      {/* Likely cause */}
      <section className="mt-6">
        <LikelyCause incident={data} />
      </section>

      {/* Checks */}
      <section className="mt-6">
        <h2 className="mb-3 font-semibold">
          Checks during the incident <span className="font-normal text-muted-foreground">· newest first</span>
        </h2>

        {data.checks.length === 0 ? (
          <p className="rounded-2xl border border-dashed border-border px-6 py-10 text-center text-sm text-muted-foreground">
            No checks were recorded for this incident.
          </p>
        ) : (
          <ul className="divide-y divide-border overflow-hidden rounded-2xl border border-border bg-card">
            {data.checks.map((check) => (
              <CheckRow key={check.checkedAt} check={check} />
            ))}
          </ul>
        )}
      </section>

      <p className="mt-6 text-sm">
        <Link to={`/monitors/${data.monitorId}`} className="font-medium hover:underline">
          View monitor
        </Link>
      </p>
    </div>
  )
}

export default IncidentDetailPage
