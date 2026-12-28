import { AdminCard, Badge, ErrorText, PageTitle } from '@/components/admin/admin-ui'
import DataTable, { type Column } from '@/components/admin/data-table'
import TablePagination from '@/components/admin/table-pagination'
import TableToolbar from '@/components/admin/table-toolbar'
import { useAdminAuditQuery } from '@/hooks/use-admin'
import { useTableState } from '@/hooks/use-table-state'
import { getErrorMessage } from '@/lib/api-error'
import { formatDateTime } from '@/lib/format'
import type { AdminAuditEntry } from '@/types/admin'

// {"Email":"a@b.com"} -> "Email: a@b.com"
const describe = (details: string) => {
  try {
    const parsed = JSON.parse(details) as Record<string, unknown>
    return Object.entries(parsed)
      .filter(([, value]) => value !== null && value !== '')
      .map(([key, value]) => `${key}: ${String(value)}`)
      .join(' · ')
  } catch {
    return details
  }
}

const columns: Column<AdminAuditEntry>[] = [
  { key: 'when', header: 'When', sortKey: 'when', firstDir: 'desc', className: 'whitespace-nowrap text-muted-foreground', cell: (entry) => formatDateTime(entry.createdAt) },
  { key: 'admin', header: 'Admin', sortKey: 'admin', cell: (entry) => entry.adminEmail ?? 'Deleted account' },
  { key: 'action', header: 'Action', sortKey: 'action', cell: (entry) => <Badge>{entry.action}</Badge> },
  { key: 'details', header: 'Details', className: 'text-muted-foreground', cell: (entry) => describe(entry.details) },
]

const AdminAuditPage = () => {
  const table = useTableState({ sort: 'when', dir: 'desc', pageSize: 50 })
  const audit = useAdminAuditQuery(table.query)

  return (
    <>
      <PageTitle title="Audit log" description="Every change an admin made." />

      {audit.isError && <ErrorText message={getErrorMessage(audit.error)} />}

      <AdminCard>
        <TableToolbar searchInput={table.searchInput} onSearch={table.setSearchInput} placeholder="Search by action or admin" />

        <DataTable
          label="Audit log"
          columns={columns}
          rows={audit.data?.items}
          rowKey={(entry) => entry.id}
          sort={table.sort}
          dir={table.dir}
          onSort={table.toggleSort}
          isLoading={audit.isPending}
          isRefreshing={audit.isPlaceholderData}
          emptyMessage={table.searchInput ? 'Nothing matches your search.' : 'Nothing has been done yet.'}
        />

        <TablePagination page={table.page} pageSize={table.pageSize} total={audit.data?.total ?? 0} onPage={table.setPage} onPageSize={table.setPageSize} />
      </AdminCard>
    </>
  )
}

export default AdminAuditPage
