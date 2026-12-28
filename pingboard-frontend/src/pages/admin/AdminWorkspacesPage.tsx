import { AdminCard, Badge, ErrorText, PageTitle } from '@/components/admin/admin-ui'
import DataTable, { type Column } from '@/components/admin/data-table'
import TablePagination from '@/components/admin/table-pagination'
import TableToolbar from '@/components/admin/table-toolbar'
import NativeSelect from '@/components/native-select'
import { useAdminPlansQuery, useAdminWorkspacesQuery, useSetWorkspacePlan } from '@/hooks/use-admin'
import { useTableState } from '@/hooks/use-table-state'
import { getErrorMessage } from '@/lib/api-error'
import { formatDate, formatDateTime } from '@/lib/format'
import type { AdminWorkspace } from '@/types/admin'

const AdminWorkspacesPage = () => {
  const table = useTableState({ sort: 'created', dir: 'desc' })
  const workspaces = useAdminWorkspacesQuery(table.query)
  const plans = useAdminPlansQuery()
  const setPlan = useSetWorkspacePlan()

  const handleChange = (workspaceId: string, planId: string, currentName: string) => {
    const next = plans.data?.find((plan) => plan.id === planId)
    const reason = window.prompt(`Move this workspace from ${currentName} to ${next?.name}? Add a reason (kept in the audit log):`)
    if (reason === null) return
    setPlan.mutate({ workspaceId, planId, reason: reason.trim() })
  }

  const columns: Column<AdminWorkspace>[] = [
    { key: 'name', header: 'Workspace', sortKey: 'name', cell: (workspace) => <span className="font-medium">{workspace.name}</span> },
    { key: 'owner', header: 'Owner', sortKey: 'owner', cell: (workspace) => <span className="text-muted-foreground">{workspace.ownerEmail ?? 'No owner'}</span> },
    {
      key: 'plan',
      header: 'Plan',
      sortKey: 'plan',
      cell: (workspace) =>
        workspace.hasSubscription ? (
          <div className="flex items-center gap-2">
            <span>{workspace.planName}</span>
            <Badge tone={workspace.subscriptionStatus === 'Active' ? 'good' : 'warn'}>{workspace.isDemoSubscription ? 'Demo' : 'Stripe'} · {workspace.subscriptionStatus}</Badge>
          </div>
        ) : (
          <NativeSelect
            aria-label={`Plan of ${workspace.name}`}
            value={workspace.planId}
            disabled={!plans.data || setPlan.isPending}
            onChange={(event) => handleChange(workspace.id, event.target.value, workspace.planName)}
            className="h-9 w-32 text-sm"
          >
            {plans.data?.map((plan) => (
              <option key={plan.id} value={plan.id}>
                {plan.name}
              </option>
            ))}
          </NativeSelect>
        ),
    },
    { key: 'members', header: 'Members', sortKey: 'members', firstDir: 'desc', align: 'right', cell: (workspace) => <span className="tabular-nums">{workspace.memberCount}</span> },
    { key: 'monitors', header: 'Monitors', sortKey: 'monitors', firstDir: 'desc', align: 'right', cell: (workspace) => <span className="tabular-nums">{workspace.monitorCount}</span> },
    {
      key: 'created',
      header: 'Created',
      sortKey: 'created',
      firstDir: 'desc',
      className: 'whitespace-nowrap text-muted-foreground',
      cell: (workspace) => <span title={formatDateTime(workspace.createdAt)}>{formatDate(workspace.createdAt)}</span>,
    },
  ]

  return (
    <>
      <PageTitle title="Workspaces" description="Every company that uses PingBoard. Click a column to sort." />

      {setPlan.isError && (
        <p role="alert" className="mb-3 text-sm text-destructive">
          {getErrorMessage(setPlan.error)}
        </p>
      )}
      {workspaces.isError && <ErrorText message={getErrorMessage(workspaces.error)} />}

      <AdminCard>
        <TableToolbar searchInput={table.searchInput} onSearch={table.setSearchInput} placeholder="Search by workspace or owner email">
          <NativeSelect aria-label="Filter by plan" value={table.filter} onChange={(event) => table.setFilter(event.target.value)} className="h-10 w-40 text-sm">
            <option value="">All plans</option>
            {plans.data?.map((plan) => (
              <option key={plan.id} value={plan.id}>
                {plan.name}
              </option>
            ))}
          </NativeSelect>
        </TableToolbar>

        <DataTable
          label="Workspaces"
          columns={columns}
          rows={workspaces.data?.items}
          rowKey={(workspace) => workspace.id}
          sort={table.sort}
          dir={table.dir}
          onSort={table.toggleSort}
          isLoading={workspaces.isPending}
          isRefreshing={workspaces.isPlaceholderData}
          emptyMessage={table.searchInput || table.filter ? 'No workspaces match your search or filter.' : 'No workspaces yet.'}
        />

        <TablePagination page={table.page} pageSize={table.pageSize} total={workspaces.data?.total ?? 0} onPage={table.setPage} onPageSize={table.setPageSize} />
      </AdminCard>
    </>
  )
}

export default AdminWorkspacesPage
