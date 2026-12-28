import { AdminCard, ErrorText, PageTitle } from '@/components/admin/admin-ui'
import DataTable, { type Column } from '@/components/admin/data-table'
import IncidentStatus from '@/components/admin/incident-status'
import TablePagination from '@/components/admin/table-pagination'
import TableToolbar from '@/components/admin/table-toolbar'
import SegmentedControl from '@/components/segmented-control'
import { useAdminIncidentsQuery } from '@/hooks/use-admin'
import { useCsvExport } from '@/hooks/use-csv-export'
import { useTableState } from '@/hooks/use-table-state'
import { incidentDuration } from '@/lib/admin-incident'
import type { CsvColumn } from '@/lib/csv'
import { getAdminIncidents } from '@/services/admin'
import { getErrorMessage } from '@/lib/api-error'
import { formatDateTime, formatTimeAgo } from '@/lib/format'
import type { AdminIncident } from '@/types/admin'

type Filter = '' | 'Ongoing' | 'Resolved'

const CSV_COLUMNS: CsvColumn<AdminIncident>[] = [
  { header: 'Monitor', value: (incident) => incident.monitorName },
  { header: 'Address', value: (incident) => incident.monitorUrl },
  { header: 'Workspace', value: (incident) => incident.workspaceName },
  { header: 'Status', value: (incident) => (incident.resolvedAt ? 'Resolved' : 'Ongoing') },
  { header: 'Started', value: (incident) => incident.startedAt },
  { header: 'Resolved', value: (incident) => incident.resolvedAt },
  { header: 'Error', value: (incident) => [incident.errorType, incident.errorMessage].filter(Boolean).join(': ') },
]

const columns: Column<AdminIncident>[] = [
  {
    key: 'monitor',
    header: 'Monitor',
    sortKey: 'monitor',
    cell: (incident) => (
      <>
        <p className="font-medium">{incident.monitorName}</p>
        <p className="max-w-56 truncate text-xs text-muted-foreground" title={incident.monitorUrl}>
          {incident.monitorUrl}
        </p>
      </>
    ),
  },
  { key: 'workspace', header: 'Workspace', sortKey: 'workspace', cell: (incident) => <span className="text-muted-foreground">{incident.workspaceName}</span> },
  { key: 'status', header: 'Status', sortKey: 'status', cell: (incident) => <IncidentStatus incident={incident} /> },
  {
    key: 'started',
    header: 'Started',
    sortKey: 'started',
    firstDir: 'desc',
    className: 'whitespace-nowrap text-muted-foreground',
    cell: (incident) => <span title={formatDateTime(incident.startedAt)}>{formatTimeAgo(incident.startedAt)}</span>,
  },
  { key: 'duration', header: 'Duration', sortKey: 'duration', firstDir: 'desc', className: 'whitespace-nowrap tabular-nums', cell: (incident) => incidentDuration(incident) },
  {
    key: 'error',
    header: 'Error',
    sortKey: 'error',
    className: 'max-w-64 truncate text-muted-foreground',
    cell: (incident) => (
      <span title={incident.errorMessage ?? undefined}>
        {incident.errorType}
        {incident.errorMessage ? `: ${incident.errorMessage}` : ''}
      </span>
    ),
  },
]

const AdminIncidentsPage = () => {
  const table = useTableState({ sort: 'started', dir: 'desc' })
  const incidents = useAdminIncidentsQuery(table.query)
  const csv = useCsvExport('incidents', CSV_COLUMNS, getAdminIncidents, table.query)

  return (
    <>
      <PageTitle title="Incidents" description="Every incident of every workspace. Refreshes by itself." />

      {incidents.isError && <ErrorText message={getErrorMessage(incidents.error)} />}

      <AdminCard>
        <TableToolbar searchInput={table.searchInput} onSearch={table.setSearchInput} placeholder="Search monitor, address, workspace or error" onExport={csv.run} isExporting={csv.isExporting} exportError={csv.error}>
          <SegmentedControl<Filter>
            label="Status"
            value={table.filter as Filter}
            options={[
              { value: '', label: 'All' },
              { value: 'Ongoing', label: 'Ongoing' },
              { value: 'Resolved', label: 'Resolved' },
            ]}
            onChange={table.setFilter}
          />
        </TableToolbar>

        <DataTable
          label="Incidents"
          columns={columns}
          rows={incidents.data?.items}
          rowKey={(incident) => incident.id}
          sort={table.sort}
          dir={table.dir}
          onSort={table.toggleSort}
          isLoading={incidents.isPending}
          isRefreshing={incidents.isPlaceholderData}
          emptyMessage={table.searchInput || table.filter ? 'No incidents match your search or filter.' : 'No incidents have happened yet.'}
        />

        <TablePagination page={table.page} pageSize={table.pageSize} total={incidents.data?.total ?? 0} onPage={table.setPage} onPageSize={table.setPageSize} />
      </AdminCard>
    </>
  )
}

export default AdminIncidentsPage
