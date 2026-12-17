import { Link, useParams } from 'react-router'
import { ArrowLeft } from 'lucide-react'

import ResponseChart from '@/components/response-chart'
import StatusChip from '@/components/status-chip'
import { useMonitorChecksQuery, useMonitorsQuery } from '@/hooks/use-monitors'
import { useWorkspace } from '@/hooks/use-workspace'
import { getErrorMessage } from '@/lib/api-error'
import { formatInterval, formatResponseTime, formatTimeAgo, formatUptime } from '@/lib/format'
import type { CheckResult, MonitorStatus } from '@/types/monitor'

const Stat = ({ label, value }: { label: string; value: string }) => (
  <div className="rounded-2xl border border-border bg-card px-5 py-4">
    <p className="text-sm text-muted-foreground">{label}</p>
    <p className="mt-1 text-2xl font-semibold tracking-tight">{value}</p>
  </div>
)

const BackLink = () => (
  <Link
    to="/monitors"
    className="mb-5 inline-flex items-center gap-1.5 text-sm text-muted-foreground transition-colors hover:text-foreground"
  >
    <ArrowLeft className="size-4" />
    Monitors
  </Link>
)

const formatCheckTime = (iso: string) =>
  new Date(iso).toLocaleString(undefined, { month: 'short', day: 'numeric', hour: 'numeric', minute: '2-digit', second: '2-digit' })

// One row of the recent checks: when, up or down, the status code, how fast, and the error if there was one.
const CheckRow = ({ check }: { check: CheckResult }) => (
  <li className="grid grid-cols-[1fr_auto] items-start gap-x-4 gap-y-1 px-5 py-3 text-sm sm:grid-cols-[10rem_5rem_4rem_5rem_1fr] sm:items-center">
    <span className="text-muted-foreground">{formatCheckTime(check.checkedAt)}</span>
    <span className={`font-medium ${check.isUp ? '' : 'text-down'}`}>{check.isUp ? 'Up' : 'Down'}</span>
    <span className="hidden sm:block">{check.statusCode ?? '—'}</span>
    <span className="hidden sm:block">{formatResponseTime(check.responseTimeMs)}</span>
    <span className="col-span-2 text-muted-foreground sm:col-span-1">{check.errorMessage}</span>
  </li>
)

// The monitor page for a real monitor: summary of the last 24 hours, the response-time chart and the latest checks.
const LiveMonitorDetail = () => {
  const { id = '' } = useParams()
  const { activeWorkspace: workspace } = useWorkspace()
  const workspaceId = workspace?.id ?? ''

  const monitors = useMonitorsQuery(workspaceId)
  const checks = useMonitorChecksQuery(workspaceId, id)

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
  const hasChartData = data?.hourlyResponseTimesMs.some((ms) => ms !== null) ?? false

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

      {/* Stats */}
      <div className="grid grid-cols-2 gap-3 lg:grid-cols-4">
        <Stat label="Uptime (24 hours)" value={formatUptime(data?.uptime24h ?? null)} />
        <Stat label="Avg response (24 hours)" value={formatResponseTime(data?.averageResponseTimeMs24h ?? null)} />
        <Stat label="Checks every" value={formatInterval(monitor.intervalSeconds)} />
        <Stat label="Last checked" value={monitor.lastCheckedAt ? formatTimeAgo(monitor.lastCheckedAt) : 'Not yet'} />
      </div>

      {/* Response time */}
      <section className="mt-6 rounded-2xl border border-border bg-card p-5 sm:p-6">
        <h2 className="font-semibold">Response time</h2>
        <p className="mb-4 mt-1 text-sm text-muted-foreground">Hourly average, last 24 hours</p>
        {data && hasChartData ? (
          <ResponseChart series={data.hourlyResponseTimesMs} />
        ) : (
          <p className="py-10 text-center text-sm text-muted-foreground">
            {checks.isLoading ? 'Loading…' : 'No successful checks yet.'}
          </p>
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
        </dl>
      </section>
    </div>
  )
}

export default LiveMonitorDetail
