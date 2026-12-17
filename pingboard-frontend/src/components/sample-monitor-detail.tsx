import { Link, useParams } from 'react-router'
import { ArrowLeft } from 'lucide-react'

import DeploySummary from '@/components/deploy-summary'
import PreviewBanner from '@/components/preview-banner'
import ResponseChart from '@/components/response-chart'
import StatusChip from '@/components/status-chip'
import UptimeStrip from '@/components/uptime-strip'
import { SAMPLE_DEPLOYS, SAMPLE_INCIDENTS, SAMPLE_MONITORS, SAMPLE_REPOSITORIES } from '@/data/sample-data'
import { formatInterval, formatResponseTime, formatUptime } from '@/lib/format'

const Stat = ({ label, value }: { label: string; value: string }) => (
  <div className="rounded-2xl border border-border bg-card px-5 py-4">
    <p className="text-sm text-muted-foreground">{label}</p>
    <p className="mt-1 text-2xl font-semibold tracking-tight">{value}</p>
  </div>
)

// The preview version of the monitor page, for the sample monitors that the Incidents preview links to.
const SampleMonitorDetail = () => {
  const { id } = useParams()
  const monitor = SAMPLE_MONITORS.find((item) => item.id === id)

  if (!monitor) {
    return (
      <div className="mx-auto max-w-5xl">
        <p className="text-muted-foreground">We couldn’t find that monitor.</p>
        <Link to="/monitors" className="mt-3 inline-flex items-center gap-1.5 text-sm font-medium hover:underline">
          <ArrowLeft className="size-4" />
          Back to monitors
        </Link>
      </div>
    )
  }

  const repository = SAMPLE_REPOSITORIES.find((repo) => repo.id === monitor.repositoryId)
  const incidents = SAMPLE_INCIDENTS.filter((incident) => incident.monitorId === monitor.id)

  return (
    <div className="mx-auto max-w-5xl">
      {/* Header */}
      <Link
        to="/monitors"
        className="mb-5 inline-flex items-center gap-1.5 text-sm text-muted-foreground transition-colors hover:text-foreground"
      >
        <ArrowLeft className="size-4" />
        Monitors
      </Link>

      <div className="mb-8 flex flex-col gap-3 sm:flex-row sm:items-start sm:justify-between">
        <div className="min-w-0">
          <h1 className="text-3xl font-semibold tracking-tight">{monitor.name}</h1>
          <p className="mt-2 break-all text-muted-foreground">
            <span className="mr-2 rounded-md bg-muted px-1.5 py-0.5 font-mono text-xs text-foreground">
              {monitor.method}
            </span>
            {monitor.url}
          </p>
        </div>
        <div className="shrink-0 pt-1 text-lg">
          <StatusChip status={monitor.status} />
        </div>
      </div>

      <PreviewBanner />

      {/* Stats */}
      <div className="grid grid-cols-2 gap-3 lg:grid-cols-4">
        <Stat label="Uptime (30 days)" value={formatUptime(monitor.uptime30d)} />
        <Stat label="Avg response" value={formatResponseTime(monitor.avgResponseMs)} />
        <Stat label="Checks every" value={formatInterval(monitor.intervalSeconds)} />
        <Stat label="Last checked" value={monitor.lastCheckedLabel} />
      </div>

      {/* Response time */}
      <section className="mt-6 rounded-2xl border border-border bg-card p-5 sm:p-6">
        <h2 className="font-semibold">Response time</h2>
        <p className="mb-4 mt-1 text-sm text-muted-foreground">Last 24 hours</p>
        {monitor.responseSeries.length > 0 ? (
          <ResponseChart series={monitor.responseSeries} />
        ) : (
          <p className="py-10 text-center text-sm text-muted-foreground">No checks yet.</p>
        )}
      </section>

      {/* Daily history */}
      <section className="mt-6 rounded-2xl border border-border bg-card p-5 sm:p-6">
        <div className="mb-4 flex items-baseline justify-between">
          <h2 className="font-semibold">Last 30 days</h2>
          <p className="text-sm text-muted-foreground">Red days had downtime</p>
        </div>
        <UptimeStrip history={monitor.history} className="h-10" />
      </section>

      {/* Details and incidents */}
      <div className="mt-6 grid gap-6 lg:grid-cols-2">
        <section className="rounded-2xl border border-border bg-card p-5 sm:p-6">
          <h2 className="font-semibold">Settings</h2>
          <dl className="mt-4 divide-y divide-border text-sm">
            <div className="flex justify-between gap-4 py-2.5">
              <dt className="text-muted-foreground">Expected status</dt>
              <dd className="font-medium">{monitor.expectedStatusCode}</dd>
            </div>
            <div className="flex justify-between gap-4 py-2.5">
              <dt className="text-muted-foreground">Method</dt>
              <dd className="font-medium">{monitor.method}</dd>
            </div>
            <div className="flex justify-between gap-4 py-2.5">
              <dt className="text-muted-foreground">Repository</dt>
              <dd className="font-medium">{repository ? `${repository.owner}/${repository.name}` : 'Not linked'}</dd>
            </div>
          </dl>
        </section>

        <section className="rounded-2xl border border-border bg-card p-5 sm:p-6">
          <h2 className="font-semibold">Incidents</h2>
          {incidents.length === 0 ? (
            <p className="mt-4 text-sm text-muted-foreground">No incidents. Nice.</p>
          ) : (
            <ul className="mt-4 grid gap-5">
              {incidents.map((incident) => {
                const deploy = SAMPLE_DEPLOYS.find((item) => item.id === incident.suspectedDeployId)
                return (
                  <li key={incident.id}>
                    <p className="text-sm font-medium">
                      {incident.errorMessage}
                      <span className="font-normal text-muted-foreground">
                        {' '}
                        · {incident.resolvedLabel === null ? 'Ongoing' : incident.durationLabel}
                      </span>
                    </p>
                    <p className="mb-2 text-sm text-muted-foreground">Started {incident.startedLabel}</p>
                    {deploy && <DeploySummary deploy={deploy} note={incident.deployGapLabel} />}
                  </li>
                )
              })}
            </ul>
          )}
        </section>
      </div>
    </div>
  )
}

export default SampleMonitorDetail
