import { AdminCard, ErrorText, Loading, PageTitle } from '@/components/admin/admin-ui'
import { useAdminHealthQuery } from '@/hooks/use-admin'
import { getErrorMessage } from '@/lib/api-error'
import { formatTimeAgo } from '@/lib/format'

type Check = { label: string; value: string; ok?: boolean; hint?: string }

const Dot = ({ ok }: { ok?: boolean }) => (
  <span aria-hidden className={`size-2.5 shrink-0 rounded-full ${ok === undefined ? 'bg-unknown' : ok ? 'bg-up' : 'bg-down'}`} />
)

const AdminHealthPage = () => {
  const health = useAdminHealthQuery()

  if (health.isPending) return <Loading />
  if (health.isError) return <ErrorText message={getErrorMessage(health.error)} />

  const data = health.data
  const checks: Check[] = [
    { label: 'Database', value: data.databaseOk ? 'Connected' : 'Unreachable', ok: data.databaseOk },
    {
      label: 'Monitor worker',
      value: data.overdueMonitors === 0 ? 'On schedule' : `${data.overdueMonitors} overdue`,
      ok: data.overdueMonitors === 0,
      hint: `Last check ${data.lastCheckAt ? formatTimeAgo(data.lastCheckAt) : 'never'} · ${data.monitorsCheckedLastHour} of ${data.activeMonitors} active monitors checked in the last hour`,
    },
    { label: 'Alerts waiting', value: String(data.pendingAlerts), ok: data.pendingAlerts < 50, hint: 'Alerts queued or waiting to retry' },
    { label: 'Failed alerts (24 h)', value: String(data.failedAlertsLast24Hours), ok: data.failedAlertsLast24Hours === 0, hint: 'Gave up after the retries' },
    { label: 'Ongoing incidents', value: String(data.ongoingIncidents), hint: 'Across all workspaces' },
    { label: 'Email (SMTP)', value: data.emailConfigured ? 'Configured' : 'Not configured', ok: data.emailConfigured, hint: 'Invitations and email alerts' },
    {
      label: 'Billing',
      value: data.billingDemo ? 'Demo mode' : data.billingConfigured ? 'Stripe configured' : 'Not configured',
      ok: data.billingConfigured,
      hint: data.billingDemo ? 'Fake checkout, nothing is charged' : 'Checkout and the billing portal',
    },
  ]

  return (
    <>
      <PageTitle title="System health" description="Refreshes every 15 seconds." />
      <div className="grid gap-4 sm:grid-cols-2 xl:grid-cols-3">
        {checks.map((check) => (
          <AdminCard key={check.label}>
            <div className="px-5 py-4">
              <div className="flex items-center gap-2 text-sm text-muted-foreground">
                <Dot ok={check.ok} />
                {check.label}
              </div>
              <p className="mt-2 text-xl font-semibold tracking-tight">{check.value}</p>
              {check.hint && <p className="mt-1 text-xs text-muted-foreground">{check.hint}</p>}
            </div>
          </AdminCard>
        ))}
      </div>
    </>
  )
}

export default AdminHealthPage
