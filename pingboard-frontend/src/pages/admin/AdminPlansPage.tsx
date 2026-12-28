import { AdminCard, ErrorText, PageTitle } from '@/components/admin/admin-ui'
import DataTable, { type Column } from '@/components/admin/data-table'
import { useAdminPlansQuery } from '@/hooks/use-admin'
import { getErrorMessage } from '@/lib/api-error'
import { formatInterval } from '@/lib/format'
import type { AdminPlan } from '@/types/admin'

const columns: Column<AdminPlan>[] = [
  { key: 'name', header: 'Plan', cell: (plan) => <span className="font-medium">{plan.name}</span> },
  { key: 'price', header: 'Price', cell: (plan) => <span className="tabular-nums">${plan.priceMonthly}/mo</span> },
  { key: 'workspaces', header: 'Workspaces', align: 'right', cell: (plan) => <span className="tabular-nums">{plan.workspaceCount}</span> },
  { key: 'monitors', header: 'Monitors', align: 'right', cell: (plan) => <span className="tabular-nums">{plan.maxMonitors}</span> },
  { key: 'interval', header: 'Fastest check', cell: (plan) => formatInterval(plan.minIntervalSeconds) },
  { key: 'members', header: 'Members', align: 'right', cell: (plan) => <span className="tabular-nums">{plan.maxMembers}</span> },
  { key: 'pages', header: 'Status pages', align: 'right', cell: (plan) => <span className="tabular-nums">{plan.maxStatusPages}</span> },
  { key: 'github', header: 'GitHub', cell: (plan) => (plan.gitHubIntegration ? 'Yes' : 'No') },
  { key: 'history', header: 'History', cell: (plan) => `${plan.checkRetentionDays} days` },
]

const AdminPlansPage = () => {
  const plans = useAdminPlansQuery()

  return (
    <>
      <PageTitle title="Plans" description="Limits and prices are defined in the database seed. Change them with a migration." />

      {plans.isError && <ErrorText message={getErrorMessage(plans.error)} />}

      <AdminCard>
        <DataTable label="Plans" columns={columns} rows={plans.data} rowKey={(plan) => plan.id} isLoading={plans.isPending} emptyMessage="No plans." />
      </AdminCard>
    </>
  )
}

export default AdminPlansPage
