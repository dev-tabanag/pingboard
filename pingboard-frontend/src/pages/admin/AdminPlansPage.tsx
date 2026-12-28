import { useAdminPlansQuery } from '@/hooks/use-admin'
import { getErrorMessage } from '@/lib/api-error'
import { formatInterval } from '@/lib/format'

const AdminPlansPage = () => {
  const plans = useAdminPlansQuery()

  if (plans.isPending) return <p role="status" className="text-sm text-muted-foreground">Loading…</p>
  if (plans.isError) return <p role="alert" className="text-sm text-destructive">{getErrorMessage(plans.error)}</p>

  return (
    <>
      <ul className="grid gap-4 md:grid-cols-3">
        {plans.data.map((plan) => (
          <li key={plan.id} className="rounded-2xl border border-border bg-card p-5">
            <h2 className="font-semibold">{plan.name}</h2>
            <p className="mt-1 text-2xl font-semibold">${plan.priceMonthly}<span className="text-sm font-normal text-muted-foreground"> / month</span></p>
            <p className="mt-1 text-sm text-muted-foreground">{plan.workspaceCount} workspaces</p>
            <dl className="mt-4 space-y-1 text-sm">
              <div className="flex justify-between"><dt className="text-muted-foreground">Monitors</dt><dd>{plan.maxMonitors}</dd></div>
              <div className="flex justify-between"><dt className="text-muted-foreground">Fastest interval</dt><dd>{formatInterval(plan.minIntervalSeconds)}</dd></div>
              <div className="flex justify-between"><dt className="text-muted-foreground">Members</dt><dd>{plan.maxMembers}</dd></div>
              <div className="flex justify-between"><dt className="text-muted-foreground">Status pages</dt><dd>{plan.maxStatusPages}</dd></div>
              <div className="flex justify-between"><dt className="text-muted-foreground">GitHub deploys</dt><dd>{plan.gitHubIntegration ? 'Yes' : 'No'}</dd></div>
              <div className="flex justify-between"><dt className="text-muted-foreground">History</dt><dd>{plan.checkRetentionDays} days</dd></div>
            </dl>
          </li>
        ))}
      </ul>
      <p className="mt-4 text-sm text-muted-foreground">
        Limits and prices are defined in the database seed. Change them with a migration.
      </p>
    </>
  )
}

export default AdminPlansPage
