import { useState } from 'react'
import { Link, useParams } from 'react-router'
import { ArrowLeft } from 'lucide-react'

import CheckRow from '@/components/check-row'
import DailyUptimeStrip from '@/components/daily-uptime-strip'
import IncidentStatusPill from '@/components/incident-status-pill'
import ResponseChart from '@/components/response-chart'
import SegmentedControl from '@/components/segmented-control'
import StatusChip from '@/components/status-chip'
import { useIncidentsQuery } from '@/hooks/use-incidents'
import { useMonitorChecksQuery, useMonitorStatsQuery, useMonitorsQuery } from '@/hooks/use-monitors'
import { useWorkspace } from '@/hooks/use-workspace'
import { getErrorMessage } from '@/lib/api-error'
import { formatDate, formatDuration, formatInterval, formatResponseTime, formatTimeAgo, formatUptime } from '@/lib/format'
import { CHECK_ERROR_LABELS } from '@/types/incident'
import type { MonitorStatus } from '@/types/monitor'
import { STATS_RANGES, type StatsRange } from '@/types/stats'

const Stat = ({ label, value, hint }: { label: string; value: string; hint?: string }) => (
  <div className="rounded-2xl border border-border bg-card px-5 py-4">
    <p className="text-sm text-muted-foreground">{label}</p>
    <p className="mt-1 text-2xl font-semibold tracking-tight">{value}</p>
    {hint && <p className="mt-0.5 text-xs text-muted-foreground">{hint}</p>}
  </div>
)

// What each range's chart shows, for the chart's subtitle.
const CHART_BUCKET: Record<StatsRange, string> = {
  Last24Hours: 'Hourly average, last 24 hours',
  Last7Days: 'Average per 6 hours, last 7 days',
  Last30Days: 'Daily average, last 30 days',
  Last90Days: 'Daily average, last 90 days',
}

// The label of a chart point: the hour, the weekday and hour, or the day. Daily points are UTC days, so they are
// formatted in UTC (not shifted by the local time zone).
const formatPointLabel = (range: StatsRange, time: string) => {
  const date = new Date(time)
  if (range === 'Last24Hours') return date.toLocaleTimeString(undefined, { hour: 'numeric' })
  if (range === 'Last7Days') return date.toLocaleString(undefined, { weekday: 'short', hour: 'numeric' })
  return date.toLocaleDateString(undefined, { month: 'short', day: 'numeric', timeZone: 'UTC' })
}

const BackLink = () => (
  <Link
    to="/monitors"
    className="mb-5 inline-flex items-center gap-1.5 text-sm text-muted-foreground transition-colors hover:text-foreground"
  >
    <ArrowLeft className="size-4" />
    Monitors
  </Link>
)

// The monitor page for a real monitor: summary of the last 24 hours, the response-time chart and the latest checks.
const LiveMonitorDetail = () => {
  const { id = '' } = useParams()
  const { activeWorkspace: workspace } = useWorkspace()
  const workspaceId = workspace?.id ?? ''

  const [range, setRange] = useState<StatsRange>('Last24Hours')

  const monitors = useMonitorsQuery(workspaceId)
  const checks = useMonitorChecksQuery(workspaceId, id)
  const stats = useMonitorStatsQuery(workspaceId, id, range)
  const incidents = useIncidentsQuery(workspaceId, { status: 'All', monitorId: id, limit: 5 })

  const monitor = monitors.data?.find((item) => item.id === id)

  if (monitors.isLoading) {
    return (
      <div className="mx-auto max-w-5xl">
        <BackLink />
        <p className="text-sm text-muted-foreground">Loading…</p>
      </div>
    )
  }

  if (monitors.isError || !monitor) {
    return (
      <div className="mx-auto max-w-5xl">
        <BackLink />
        <p role={monitors.isError ? 'alert' : undefined} className="text-muted-foreground">
          {monitors.isError ? getErrorMessage(monitors.error) : 'We couldn’t find that monitor. It may have been deleted.'}
        </p>
      </div>
    )
  }

  const status = monitor.currentStatus.toLowerCase() as MonitorStatus
  const data = checks.data
  const statsData = stats.data
  // While another range loads, the old numbers stay on screen (dimmed). The labels follow the data that is shown, so a
  // label never names a range its numbers don't belong to.
  const shownRange = statsData?.range ?? range
  const period = STATS_RANGES.find((option) => option.value === shownRange)?.period ?? ''
  const isLoadingRange = stats.isPlaceholderData
  const hasChartData = statsData?.responseTimes.some((point) => point.averageMs !== null) ?? false

  return (
    <div className="mx-auto max-w-5xl">
      {/* Header */}
      <BackLink />

      <div className="mb-8 flex flex-col gap-3 sm:flex-row sm:items-start sm:justify-between">
        <div className="min-w-0">
          <h1 className="text-3xl font-semibold tracking-tight">{monitor.name}</h1>
          <p className="mt-2 break-all text-muted-foreground">
            <span className="mr-2 rounded-md bg-muted px-1.5 py-0.5 font-mono text-xs text-foreground">
              {monitor.method.toUpperCase()}
            </span>
            {monitor.url}
          </p>
        </div>
        <div className="shrink-0 pt-1 text-lg">
          {monitor.isActive ? (
            <StatusChip status={status} />
          ) : (
            <span className="rounded-md bg-muted px-2.5 py-1 text-sm font-medium text-muted-foreground">Paused</span>
          )}
        </div>
      </div>

      {monitor.isActive && status === 'down' && monitor.lastErrorMessage && (
        <p
          role="status"
          className="mb-6 rounded-xl border border-destructive/30 bg-destructive/10 px-4 py-3 text-sm text-destructive"
        >
          {monitor.lastErrorMessage}
        </p>
      )}

      {/* Range */}
      <div className="mb-3 flex justify-end">
        <SegmentedControl
          label="Time range"
          options={STATS_RANGES.map((option) => ({ value: option.value, label: option.label }))}
          value={range}
          onChange={setRange}
        />
      </div>

      {stats.isError && (
        <p role="alert" className="mb-3 text-sm text-destructive">
          {getErrorMessage(stats.error)}
        </p>
      )}

      {/* Stats */}
      <div className={`grid grid-cols-2 gap-3 transition-opacity lg:grid-cols-4 ${isLoadingRange ? 'opacity-60' : ''}`}>
        <Stat label={`Uptime (${period})`} value={formatUptime(statsData?.uptimePercent ?? null)} />
        <Stat
          label={`Avg response (${period})`}
          value={formatResponseTime(statsData?.averageResponseTimeMs ?? null)}
          hint={statsData?.p95ResponseTimeMs != null ? `p95 ${formatResponseTime(statsData.p95ResponseTimeMs)}` : undefined}
        />
        <Stat
          label={`Incidents (${period})`}
          value={statsData ? String(statsData.incidentCount) : '—'}
          hint={statsData ? (statsData.incidentCount > 0 ? `${formatDuration(statsData.downtimeSeconds)} down` : 'No downtime') : undefined}
        />
        <Stat label="Last checked" value={monitor.lastCheckedAt ? formatTimeAgo(monitor.lastCheckedAt) : 'Not yet'} />
      </div>

      {/* Response time */}
      <section className={`mt-6 rounded-2xl border border-border bg-card p-5 transition-opacity sm:p-6 ${isLoadingRange ? 'opacity-60' : ''}`}>
        <h2 className="font-semibold">Response time</h2>
        <p className="mb-4 mt-1 text-sm text-muted-foreground">
          {CHART_BUCKET[shownRange]}
          {statsData?.maxResponseTimeMs != null && ` · slowest ${formatResponseTime(statsData.maxResponseTimeMs)}`}
        </p>
        {statsData && hasChartData ? (
          <ResponseChart
            series={statsData.responseTimes.map((point) => point.averageMs)}
            labels={statsData.responseTimes.map((point) => formatPointLabel(shownRange, point.time))}
            ariaLabel={`Response time over the last ${period}`}
          />
        ) : (
          <p className="py-10 text-center text-sm text-muted-foreground">
            {stats.isLoading ? 'Loading…' : `No successful checks in the last ${period}.`}
          </p>
        )}
      </section>

      {/* Daily uptime */}
      <section className="mt-6 rounded-2xl border border-border bg-card p-5 sm:p-6">
        <h2 className="font-semibold">Daily uptime</h2>
        <p className="mb-4 mt-1 text-sm text-muted-foreground">
          Last {statsData?.dailyUptime.length ?? (range === 'Last90Days' ? 90 : 30)} days. Hover a bar for that day’s uptime.
        </p>
        {statsData ? (
          <DailyUptimeStrip days={statsData.dailyUptime} />
        ) : (
          <p className="py-6 text-center text-sm text-muted-foreground">{stats.isLoading ? 'Loading…' : ''}</p>
        )}
      </section>

      {/* Incidents */}
      <section className="mt-6" aria-labelledby="monitor-incidents">
        <div className="mb-3 flex items-baseline justify-between">
          <h2 id="monitor-incidents" className="font-semibold">
            Incidents
          </h2>
          {incidents.data && incidents.data.total > 0 && (
            <Link
              to={`/incidents?monitor=${id}`}
              className="text-sm text-muted-foreground hover:text-foreground hover:underline"
            >
              View all {incidents.data.total}
            </Link>
          )}
        </div>

        {incidents.isError && (
          <p role="alert" className="text-sm text-destructive">
            {getErrorMessage(incidents.error)}
          </p>
        )}

        {incidents.data && incidents.data.items.length === 0 && (
          <p className="rounded-2xl border border-dashed border-border px-6 py-8 text-center text-sm text-muted-foreground">
            No incidents for this monitor.
          </p>
        )}

        {incidents.data && incidents.data.items.length > 0 && (
          <ul className="divide-y divide-border overflow-hidden rounded-2xl border border-border bg-card">
            {incidents.data.items.map((incident) => (
              <li key={incident.id}>
                <Link
                  to={`/incidents/${incident.id}`}
                  className="flex flex-wrap items-center justify-between gap-x-4 gap-y-1 px-5 py-3.5 text-sm transition-colors hover:bg-muted/50"
                >
                  <span className="flex min-w-0 items-center gap-2.5">
                    <IncidentStatusPill isOngoing={incident.isOngoing} />
                    <span className="truncate">
                      {CHECK_ERROR_LABELS[incident.errorType]}
                      {incident.errorMessage && (
                        <span className="text-muted-foreground"> · {incident.errorMessage}</span>
                      )}
                    </span>
                  </span>
                  <span className="shrink-0 text-muted-foreground">
                    {formatTimeAgo(incident.startedAt)} · {incident.isOngoing ? 'still down' : formatDuration(incident.durationSeconds)}
                  </span>
                </Link>
              </li>
            ))}
          </ul>
        )}
      </section>

      {/* Recent checks */}
      <section className="mt-6">
        <h2 className="mb-3 font-semibold">
          Recent checks <span className="font-normal text-muted-foreground">· last {data?.recent.length ?? 0}</span>
        </h2>

        {checks.isError && (
          <p role="alert" className="text-sm text-destructive">
            {getErrorMessage(checks.error)}
          </p>
        )}

        {data && data.recent.length === 0 && (
          <p className="rounded-2xl border border-dashed border-border px-6 py-10 text-center text-sm text-muted-foreground">
            {monitor.isActive ? 'No checks yet. The first one runs within a few seconds.' : 'This monitor is paused.'}
          </p>
        )}

        {data && data.recent.length > 0 && (
          <ul className="divide-y divide-border overflow-hidden rounded-2xl border border-border bg-card">
            {data.recent.map((check) => (
              <CheckRow key={check.checkedAt} check={check} />
            ))}
          </ul>
        )}
      </section>

      {/* Settings */}
      <section className="mt-6 rounded-2xl border border-border bg-card p-5 sm:p-6">
        <h2 className="font-semibold">Settings</h2>
        <dl className="mt-4 divide-y divide-border text-sm">
          <div className="flex justify-between gap-4 py-2.5">
            <dt className="text-muted-foreground">Checks every</dt>
            <dd className="font-medium">{formatInterval(monitor.intervalSeconds)}</dd>
          </div>
          <div className="flex justify-between gap-4 py-2.5">
            <dt className="text-muted-foreground">Expected status</dt>
            <dd className="font-medium">{monitor.expectedStatusCode}</dd>
          </div>
          <div className="flex justify-between gap-4 py-2.5">
            <dt className="text-muted-foreground">Timeout</dt>
            <dd className="font-medium">{monitor.timeoutSeconds} seconds</dd>
          </div>
          <div className="flex justify-between gap-4 py-2.5">
            <dt className="text-muted-foreground">Follow redirects</dt>
            <dd className="font-medium">{monitor.followRedirects ? 'Yes' : 'No'}</dd>
          </div>
          {monitor.expectedKeyword && (
            <div className="flex justify-between gap-4 py-2.5">
              <dt className="text-muted-foreground">Page must contain</dt>
              <dd className="break-all text-right font-medium">{monitor.expectedKeyword}</dd>
            </div>
          )}
          {monitor.sslExpiryWarnDays !== null && (
            <div className="flex justify-between gap-4 py-2.5">
              <dt className="text-muted-foreground">SSL certificate</dt>
              <dd className="text-right font-medium">
                {monitor.sslExpiresAt ? `Expires ${formatDate(monitor.sslExpiresAt)}` : 'Not read yet'}
                <span className="block text-xs font-normal text-muted-foreground">Warns {monitor.sslExpiryWarnDays} days before</span>
              </dd>
            </div>
          )}
        </dl>
      </section>
    </div>
  )
}

export default LiveMonitorDetail
