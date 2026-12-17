import { Link } from 'react-router'
import { CheckCircle2, ChevronRight, TriangleAlert } from 'lucide-react'

import StatusChip from '@/components/status-chip'
import { formatDuration, formatResponseTime, formatTimeAgo, formatUptime } from '@/lib/format'
import type { Dashboard, DashboardMonitor } from '@/types/dashboard'
import type { MonitorStatus } from '@/types/monitor'

const Stat = ({ label, value, hint }: { label: string; value: string; hint?: string }) => (
  <div className="rounded-2xl border border-border bg-card px-5 py-4">
    <p className="text-sm text-muted-foreground">{label}</p>
    <p className="mt-1 text-2xl font-semibold tracking-tight">{value}</p>
    {hint && <p className="mt-0.5 text-xs text-muted-foreground">{hint}</p>}
  </div>
)

// "3 up, 1 down, 2 paused": only the parts that are not zero.
const describeCounts = (counts: Dashboard['monitors']) =>
  [
    counts.up > 0 && `${counts.up} up`,
    counts.down > 0 && `${counts.down} down`,
    counts.pending > 0 && `${counts.pending} pending`,
    counts.paused > 0 && `${counts.paused} paused`,
  ]
    .filter(Boolean)
    .join(', ')

const MonitorRow = ({ monitor }: { monitor: DashboardMonitor }) => (
  <li>
    <Link
      to={`/monitors/${monitor.id}`}
      className="grid grid-cols-[1fr_auto] items-center gap-x-4 gap-y-1 px-5 py-3.5 text-sm transition-colors hover:bg-muted/50 sm:grid-cols-[1fr_6rem_5rem_5rem_5rem_1rem]"
    >
      <span className="min-w-0">
        <span className="block truncate font-medium">{monitor.name}</span>
        <span className="block truncate text-xs text-muted-foreground">{monitor.url}</span>
      </span>

      {monitor.isActive ? (
        <StatusChip status={monitor.currentStatus.toLowerCase() as MonitorStatus} />
      ) : (
        <span className="text-sm font-medium text-muted-foreground">Paused</span>
      )}

      <span className="hidden sm:block" title="Uptime, last 24 hours">
        {formatUptime(monitor.uptime24h)}
      </span>
      <span className="hidden sm:block" title="Uptime, last 30 days">
        {formatUptime(monitor.uptime30d)}
      </span>
      <span className="hidden sm:block" title="Average response, last 24 hours">
        {formatResponseTime(monitor.averageResponseTimeMs24h)}
      </span>
      <ChevronRight aria-hidden className="hidden size-4 text-muted-foreground sm:block" />
    </Link>
  </li>
)

// The numbers of the workspace: how many monitors are up, uptime, ongoing incidents and a row per monitor.
const DashboardOverview = ({ dashboard }: { dashboard: Dashboard }) => {
  const { monitors } = dashboard
  const active = monitors.total - monitors.paused

  return (
    <div className="space-y-6">
      {/* Stats */}
      <div className="grid grid-cols-2 gap-3 lg:grid-cols-4">
        <Stat label="Monitors up" value={`${monitors.up} of ${active}`} hint={describeCounts(monitors)} />
        <Stat
          label="Ongoing incidents"
          value={String(dashboard.ongoingIncidentCount)}
          hint={`${dashboard.incidentsLast30Days} in the last 30 days`}
        />
        <Stat label="Uptime (24 hours)" value={formatUptime(dashboard.uptime24h)} hint={`${formatUptime(dashboard.uptime30d)} over 30 days`} />
        <Stat label="Avg response (24 hours)" value={formatResponseTime(dashboard.averageResponseTimeMs24h)} />
      </div>

      {/* Ongoing incidents */}
      {dashboard.ongoingIncidents.length === 0 ? (
        <p className="flex items-center gap-2 rounded-2xl border border-border bg-card px-5 py-4 text-sm text-muted-foreground">
          <CheckCircle2 aria-hidden className="size-4 text-up" />
          No ongoing incidents.
        </p>
      ) : (
        <section aria-labelledby="ongoing-incidents" className="overflow-hidden rounded-2xl border border-destructive/30 bg-card">
          <div className="flex items-center justify-between border-b border-border px-5 py-3.5">
            <h2 id="ongoing-incidents" className="flex items-center gap-2 font-semibold text-destructive">
              <TriangleAlert aria-hidden className="size-4" />
              Ongoing incidents
            </h2>
            <Link to="/incidents" className="text-sm text-muted-foreground hover:text-foreground hover:underline">
              View all
            </Link>
          </div>
          <ul className="divide-y divide-border">
            {dashboard.ongoingIncidents.map((incident) => (
              <li key={incident.id}>
                <Link
                  to={`/incidents/${incident.id}`}
                  className="flex items-start gap-4 px-5 py-3.5 text-sm transition-colors hover:bg-muted/50"
                >
                  <span className="min-w-0 flex-1">
                    <span className="block font-medium">{incident.monitorName}</span>
                    <span className="block text-muted-foreground">{incident.errorMessage ?? incident.errorType}</span>
                  </span>
                  <span className="shrink-0 text-right text-muted-foreground">
                    <span className="block">Down for {formatDuration(incident.durationSeconds)}</span>
                    <span className="block text-xs">since {formatTimeAgo(incident.startedAt)}</span>
                  </span>
                </Link>
              </li>
            ))}
          </ul>
        </section>
      )}

      {/* Monitors */}
      <section aria-labelledby="monitors-heading">
        <div className="mb-3 flex items-baseline justify-between">
          <h2 id="monitors-heading" className="font-semibold">
            Monitors
          </h2>
          <Link to="/monitors" className="text-sm text-muted-foreground hover:text-foreground hover:underline">
            Manage
          </Link>
        </div>

        <div className="overflow-hidden rounded-2xl border border-border bg-card">
          <div
            aria-hidden
            className="hidden grid-cols-[1fr_6rem_5rem_5rem_5rem_1rem] gap-x-4 border-b border-border px-5 py-2.5 text-xs text-muted-foreground sm:grid"
          >
            <span>Monitor</span>
            <span>Status</span>
            <span>24 h</span>
            <span>30 d</span>
            <span>Response</span>
            <span />
          </div>
          <ul className="divide-y divide-border">
            {dashboard.monitorList.map((monitor) => (
              <MonitorRow key={monitor.id} monitor={monitor} />
            ))}
          </ul>
        </div>
      </section>
    </div>
  )
}

export default DashboardOverview
