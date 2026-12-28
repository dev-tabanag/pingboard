import { useState } from 'react'

import AdminPager from '@/components/admin-pager'
import { AdminCard, AdminTable, EmptyRow, ErrorText, Loading, PageTitle, Td, Th } from '@/components/admin/admin-ui'
import IncidentStatus from '@/components/admin/incident-status'
import SegmentedControl from '@/components/segmented-control'
import { useAdminIncidentsQuery } from '@/hooks/use-admin'
import { getErrorMessage } from '@/lib/api-error'
import { incidentDuration } from '@/lib/admin-incident'
import { formatDateTime } from '@/lib/format'
import { PAGE_SIZE } from '@/services/admin'

type Status = 'All' | 'Ongoing' | 'Resolved'

const AdminIncidentsPage = () => {
  const [status, setStatus] = useState<Status>('All')
  const [offset, setOffset] = useState(0)
  const incidents = useAdminIncidentsQuery(status, offset)

  return (
    <>
      <PageTitle
        title="Incidents"
        description="Every incident of every workspace. Refreshes by itself."
        actions={
          <SegmentedControl
            label="Status"
            value={status}
            options={[
              { value: 'All', label: 'All' },
              { value: 'Ongoing', label: 'Ongoing' },
              { value: 'Resolved', label: 'Resolved' },
            ]}
            onChange={(value) => {
              setStatus(value)
              setOffset(0)
            }}
          />
        }
      />

      {incidents.isError && <ErrorText message={getErrorMessage(incidents.error)} />}
      {incidents.isPending && <Loading />}

      {incidents.data && (
        <AdminCard>
          <AdminTable label="Incidents">
            <thead>
              <tr>
                <Th>Monitor</Th>
                <Th>Workspace</Th>
                <Th>Status</Th>
                <Th>Started</Th>
                <Th>Duration</Th>
                <Th>Error</Th>
              </tr>
            </thead>
            <tbody>
              {incidents.data.items.map((incident) => (
                <tr key={incident.id}>
                  <Td>
                    <p className="font-medium">{incident.monitorName}</p>
                    <p className="max-w-56 truncate text-xs text-muted-foreground">{incident.monitorUrl}</p>
                  </Td>
                  <Td className="text-muted-foreground">{incident.workspaceName}</Td>
                  <Td>
                    <IncidentStatus incident={incident} />
                  </Td>
                  <Td className="whitespace-nowrap text-muted-foreground">{formatDateTime(incident.startedAt)}</Td>
                  <Td className="whitespace-nowrap tabular-nums">{incidentDuration(incident)}</Td>
                  <Td className="max-w-64 truncate text-muted-foreground" title={incident.errorMessage ?? undefined}>
                    {incident.errorType}
                    {incident.errorMessage ? `: ${incident.errorMessage}` : ''}
                  </Td>
                </tr>
              ))}
              {incidents.data.items.length === 0 && <EmptyRow colSpan={6}>No incidents.</EmptyRow>}
            </tbody>
          </AdminTable>
        </AdminCard>
      )}
      {incidents.data && <AdminPager offset={offset} pageSize={PAGE_SIZE} total={incidents.data.total} onChange={setOffset} />}
    </>
  )
}

export default AdminIncidentsPage
