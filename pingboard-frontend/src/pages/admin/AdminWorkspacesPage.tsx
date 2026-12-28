import { AdminCard, Badge, ErrorText, PageTitle } from '@/components/admin/admin-ui'
import DataTable, { type Column } from '@/components/admin/data-table'
import TablePagination from '@/components/admin/table-pagination'
import TableToolbar from '@/components/admin/table-toolbar'
import PlanChangeDialog from '@/components/admin/plan-change-dialog'
import { useConfirmTarget } from '@/hooks/use-confirm-target'
import NativeSelect from '@/components/native-select'
import { useAdminPlansQuery, useAdminWorkspacesQuery, useSetWorkspacePlan } from '@/hooks/use-admin'
import { useCsvExport } from '@/hooks/use-csv-export'
import { useTableState } from '@/hooks/use-table-state'
import type { CsvColumn } from '@/lib/csv'
import { getAdminWorkspaces } from '@/services/admin'
import { getErrorMessage } from '@/lib/api-error'
import { formatDate, formatDateTime } from '@/lib/format'
import type { AdminWorkspace } from '@/types/admin'

const CSV_COLUMNS: CsvColumn<AdminWorkspace>[] = [
  { header: 'Workspace', value: (workspace) => workspace.name },
  { header: 'Owner', value: (workspace) => workspace.ownerEmail },
  { header: 'Plan', value: (workspace) => workspace.planName },
  { header: 'Subscription', value: (workspace) => (workspace.hasSubscription ? `${workspace.isDemoSubscription ? 'Demo' : 'Stripe'} ${workspace.subscriptionStatus}` : '') },
  { header: 'Members', value: (workspace) => workspace.memberCount },
  { header: 'Monitors', value: (workspace) => workspace.monitorCount },
  { header: 'Created', value: (workspace) => workspace.createdAt },
]

type PlanChange = { workspace: AdminWorkspace; planId: string }

const AdminWorkspacesPage = () => {
  const table = useTableState({ sort: 'created', dir: 'desc' })
  const workspaces = useAdminWorkspacesQuery(table.query)
  const plans = useAdminPlansQuery()
  const setPlan = useSetWorkspacePlan()
  const csv = useCsvExport('workspaces', CSV_COLUMNS, getAdminWorkspaces, table.query)
  const dialog = useConfirmTarget<PlanChange>()

  const handleConfirm = (change: PlanChange, reason: string) => {
    setPlan
      .mutateAsync({ workspaceId: change.workspace.id, planId: change.planId, reason })
      .then(() => dialog.close())
      .catch((caught) => dialog.setError(getErrorMessage(caught)))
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
            onChange={(event) => dialog.ask({ workspace, planId: event.target.value })}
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

      {workspaces.isError && <ErrorText message={getErrorMessage(workspaces.error)} />}

      <AdminCard>
        <TableToolbar searchInput={table.searchInput} onSearch={table.setSearchInput} placeholder="Search by workspace or owner email" onExport={csv.run} isExporting={csv.isExporting} exportError={csv.error}>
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

      {dialog.target && (
        <PlanChangeDialog
          open={dialog.open}
          onOpenChange={dialog.onOpenChange}
          workspaceName={dialog.target.workspace.name}
          fromPlan={dialog.target.workspace.planName}
          toPlan={plans.data?.find((plan) => plan.id === dialog.target!.planId)?.name ?? ''}
          isPending={setPlan.isPending}
          error={dialog.error}
          onConfirm={(reason) => handleConfirm(dialog.target!, reason)}
        />
      )}
    </>
  )
}

export default AdminWorkspacesPage
