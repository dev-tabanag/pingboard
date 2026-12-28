import { AdminCard, AdminTable, ErrorText, Loading, PageTitle, Td, Th } from '@/components/admin/admin-ui'
import { useAdminPlansQuery } from '@/hooks/use-admin'
import { getErrorMessage } from '@/lib/api-error'
import { formatInterval } from '@/lib/format'

const AdminPlansPage = () => {
  const plans = useAdminPlansQuery()

  return (
    <>
      <PageTitle title="Plans" description="Limits and prices are defined in the database seed. Change them with a migration." />

      {plans.isPending && <Loading />}
      {plans.isError && <ErrorText message={getErrorMessage(plans.error)} />}

      {plans.data && (
        <AdminCard>
          <AdminTable label="Plans">
            <thead>
              <tr>
                <Th>Plan</Th>
                <Th>Price</Th>
                <Th>Workspaces</Th>
                <Th>Monitors</Th>
                <Th>Fastest check</Th>
                <Th>Members</Th>
                <Th>Status pages</Th>
                <Th>GitHub</Th>
                <Th>History</Th>
              </tr>
            </thead>
            <tbody>
              {plans.data.map((plan) => (
                <tr key={plan.id}>
                  <Td className="font-medium">{plan.name}</Td>
                  <Td className="tabular-nums">${plan.priceMonthly}/mo</Td>
                  <Td className="tabular-nums">{plan.workspaceCount}</Td>
                  <Td className="tabular-nums">{plan.maxMonitors}</Td>
                  <Td>{formatInterval(plan.minIntervalSeconds)}</Td>
                  <Td className="tabular-nums">{plan.maxMembers}</Td>
                  <Td className="tabular-nums">{plan.maxStatusPages}</Td>
                  <Td>{plan.gitHubIntegration ? 'Yes' : 'No'}</Td>
                  <Td>{plan.checkRetentionDays} days</Td>
                </tr>
              ))}
            </tbody>
          </AdminTable>
        </AdminCard>
      )}
    </>
  )
}

export default AdminPlansPage
