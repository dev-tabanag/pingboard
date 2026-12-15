import { useState } from 'react'
import { Link } from 'react-router'

import DeploySummary from '@/components/deploy-summary'
import PageHeader from '@/components/page-header'
import PreviewBanner from '@/components/preview-banner'
import SegmentedControl from '@/components/segmented-control'
import { SAMPLE_DEPLOYS, SAMPLE_INCIDENTS } from '@/data/sample-data'
import type { ErrorType } from '@/types/incident'

type Filter = 'all' | 'ongoing' | 'resolved'

const ERROR_LABELS: Record<ErrorType, string> = {
  Dns: 'DNS error',
  Timeout: 'Timeout',
  Ssl: 'SSL error',
  ConnectionRefused: 'Connection refused',
  UnexpectedStatus: 'Unexpected status',
}

const IncidentsPage = () => {
  const [filter, setFilter] = useState<Filter>('all')

  const ongoingCount = SAMPLE_INCIDENTS.filter((incident) => incident.resolvedLabel === null).length
  const resolvedCount = SAMPLE_INCIDENTS.length - ongoingCount

  const incidents = SAMPLE_INCIDENTS.filter((incident) => {
    if (filter === 'ongoing') return incident.resolvedLabel === null
    if (filter === 'resolved') return incident.resolvedLabel !== null
    return true
  })

  return (
    <div className="mx-auto max-w-5xl">
      <PageHeader
        title="Incidents"
        description="What went down, and the deploy that most likely caused it."
      />

      <PreviewBanner />

      {/* Filters */}
      <div className="mb-4">
        <SegmentedControl
          label="Filter incidents"
          value={filter}
          onChange={setFilter}
          options={[
            { value: 'all', label: 'All', count: SAMPLE_INCIDENTS.length },
            { value: 'ongoing', label: 'Ongoing', count: ongoingCount },
            { value: 'resolved', label: 'Resolved', count: resolvedCount },
          ]}
        />
      </div>

      {/* List */}
      {incidents.length === 0 ? (
        <p className="rounded-2xl border border-dashed border-border px-6 py-12 text-center text-muted-foreground">
          No incidents here.
        </p>
      ) : (
        <ul className="grid gap-4">
          {incidents.map((incident) => {
            const isOngoing = incident.resolvedLabel === null
            const deploy = SAMPLE_DEPLOYS.find((item) => item.id === incident.suspectedDeployId)

            return (
              <li key={incident.id} className="rounded-2xl border border-border bg-card p-5 sm:p-6">
                {/* Summary */}
                <div className="flex flex-wrap items-start justify-between gap-x-4 gap-y-2">
                  <div className="min-w-0">
                    <div className="flex flex-wrap items-center gap-2.5">
                      <Link to={`/monitors/${incident.monitorId}`} className="font-semibold hover:underline">
                        {incident.monitorName}
                      </Link>
                      <span
                        className={`inline-flex items-center gap-1.5 rounded-full px-2.5 py-0.5 text-xs font-medium ${
                          isOngoing ? 'bg-down/10 text-down' : 'bg-muted text-muted-foreground'
                        }`}
                      >
                        <span aria-hidden className={`size-1.5 rounded-full ${isOngoing ? 'bg-down' : 'bg-up'}`} />
                        {isOngoing ? 'Ongoing' : 'Resolved'}
                      </span>
                    </div>
                    <p className="mt-1.5 text-sm text-muted-foreground">
                      {ERROR_LABELS[incident.errorType]} · {incident.errorMessage}
                    </p>
                  </div>

                  <div className="text-sm text-muted-foreground sm:text-right">
                    <p>Started {incident.startedLabel}</p>
                    <p>{isOngoing ? 'Still down' : `Lasted ${incident.durationLabel}`}</p>
                  </div>
                </div>

                {/* Suspected deploy */}
                <div className="mt-4 rounded-xl bg-muted px-4 py-3.5">
                  <p className="mb-2 text-xs font-medium text-muted-foreground">Likely cause</p>
                  {deploy ? (
                    <DeploySummary deploy={deploy} note={incident.deployGapLabel} />
                  ) : (
                    <p className="text-sm text-muted-foreground">
                      No deploy in the 30 minutes before this incident started.
                    </p>
                  )}
                </div>
              </li>
            )
          })}
        </ul>
      )}
    </div>
  )
}

export default IncidentsPage
