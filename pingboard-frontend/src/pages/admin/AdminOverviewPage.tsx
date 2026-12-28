import { useAdminOverviewQuery } from '@/hooks/use-admin'
import { getErrorMessage } from '@/lib/api-error'

const Stat = ({ label, value, note }: { label: string; value: number; note?: string }) => (
  <div className="rounded-2xl border border-border bg-card p-5">
    <p className="text-sm text-muted-foreground">{label}</p>
    <p className="mt-1 text-3xl font-semibold tracking-tight">{value.toLocaleString()}</p>
    {note && <p className="mt-1 text-xs text-muted-foreground">{note}</p>}
  </div>
)

const AdminOverviewPage = () => {
  const overview = useAdminOverviewQuery()

  if (overview.isPending) return <p role="status" className="text-sm text-muted-foreground">Loading…</p>
  if (overview.isError) return <p role="alert" className="text-sm text-destructive">{getErrorMessage(overview.error)}</p>

  const data = overview.data
  return (
    <>
      <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-4">
        <Stat label="Users" value={data.users} note={`${data.usersLast7Days} new in 7 days`} />
        <Stat label="Workspaces" value={data.workspaces} note={`${data.paidWorkspaces} paying`} />
        <Stat label="Monitors" value={data.monitors} note={`${data.activeMonitors} active`} />
        <Stat label="Ongoing incidents" value={data.ongoingIncidents} />
      </div>

      <section aria-labelledby="by-plan" className="mt-8 rounded-2xl border border-border bg-card p-5 sm:p-6">
        <h2 id="by-plan" className="font-semibold">
          Workspaces by plan
        </h2>
        <ul className="mt-3 divide-y divide-border text-sm">
          {data.workspacesByPlan.map((row) => (
            <li key={row.planName} className="flex justify-between py-2">
              <span>{row.planName}</span>
              <span className="tabular-nums">{row.count}</span>
            </li>
          ))}
        </ul>
      </section>
    </>
  )
}

export default AdminOverviewPage
