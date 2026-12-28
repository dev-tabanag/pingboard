import DailyUptimeStrip from '@/components/daily-uptime-strip'
import { formatDateTime, formatDuration, formatUptime } from '@/lib/format'
import { OVERALL_DISPLAY, PUBLIC_STATUS_DISPLAY, type PublicStatusPage } from '@/types/status-page'

// The content of a status page, below its title. Used by the public page and by the preview in the app.
const StatusPageView = ({ page }: { page: PublicStatusPage }) => {
  if (page.monitors.length === 0) {
    return (
      <p className="border-t border-border px-5 py-10 text-center text-sm text-muted-foreground sm:px-6">
        No services are listed yet.
      </p>
    )
  }

  const overall = OVERALL_DISPLAY[page.status]

  return (
    <>
      {/* Overall status */}
      <p className={`border-y border-border px-5 py-3 text-sm font-medium sm:px-6 ${overall.className}`}>
        {overall.label}
      </p>

      {/* Services */}
      <ul className="divide-y divide-border">
        {page.monitors.map((monitor, index) => {
          const { label, dotClass, textClass } = PUBLIC_STATUS_DISPLAY[monitor.status]
          return (
            // Names can repeat, and the list is only ever replaced as a whole.
            <li key={index} className="px-5 py-4 sm:px-6">
              <div className="mb-2.5 flex items-start justify-between gap-4">
                <p className="min-w-0 break-words font-medium">{monitor.name}</p>
                <span className={`inline-flex shrink-0 items-center gap-1.5 text-sm font-medium ${textClass}`}>
                  <span aria-hidden className={`size-2 rounded-full ${dotClass}`} />
                  {label}
                </span>
              </div>
              <DailyUptimeStrip days={monitor.dailyUptime} className="h-7" />
              <p className="mt-1 text-center text-xs text-muted-foreground">
                {monitor.uptimePercent90d === null
                  ? 'No checks yet'
                  : `${formatUptime(monitor.uptimePercent90d)} uptime in the last 90 days`}
              </p>
            </li>
          )
        })}
      </ul>

      {/* Incidents */}
      <div className="border-t border-border px-5 py-5 sm:px-6">
        <h2 className="text-sm font-semibold">Recent incidents</h2>
        {page.incidents.length === 0 ? (
          <p className="mt-2 text-sm text-muted-foreground">No incidents in the last 30 days.</p>
        ) : (
          <ul className="mt-3 grid gap-3">
            {page.incidents.map((incident, index) => (
              <li key={index} className="text-sm">
                <p className="break-words font-medium">
                  {incident.monitorName}
                  <span className={`font-normal ${incident.resolvedAt ? 'text-muted-foreground' : 'text-down'}`}>
                    {' '}
                    · {incident.resolvedAt ? 'Resolved' : 'Ongoing'}
                  </span>
                </p>
                <p className="text-muted-foreground">
                  {formatDateTime(incident.startedAt)} ·{' '}
                  {incident.resolvedAt ? 'lasted' : 'for'} {formatDuration(incident.durationSeconds)}
                </p>
              </li>
            ))}
          </ul>
        )}
      </div>
    </>
  )
}

export default StatusPageView
