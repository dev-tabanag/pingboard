import { useAdminHealthQuery } from '@/hooks/use-admin'
import { getErrorMessage } from '@/lib/api-error'
import { formatTimeAgo } from '@/lib/format'

const Row = ({ label, value, ok }: { label: string; value: string; ok?: boolean }) => (
  <li className="flex items-center justify-between gap-4 px-5 py-3 text-sm">
    <span>{label}</span>
    <span className={ok === undefined ? '' : ok ? 'text-up' : 'text-down'}>{value}</span>
  </li>
)

const AdminHealthPage = () => {
  const health = useAdminHealthQuery()

  if (health.isPending) return <p role="status" className="text-sm text-muted-foreground">Loading…</p>
  if (health.isError) return <p role="alert" className="text-sm text-destructive">{getErrorMessage(health.error)}</p>

  const data = health.data
  return (
    <ul className="divide-y divide-border overflow-hidden rounded-2xl border border-border bg-card">
      <Row label="Database" value={data.databaseOk ? 'Connected' : 'Unreachable'} ok={data.databaseOk} />
      <Row label="Last check" value={data.lastCheckAt ? formatTimeAgo(data.lastCheckAt) : 'None yet'} ok={data.activeMonitors === 0 || (data.lastCheckAt !== null && data.overdueMonitors === 0)} />
      <Row label="Active monitors" value={String(data.activeMonitors)} />
      <Row label="Checked in the last hour" value={String(data.monitorsCheckedLastHour)} />
      <Row label="Overdue monitors" value={String(data.overdueMonitors)} ok={data.overdueMonitors === 0} />
      <Row label="Alerts waiting to be sent" value={String(data.pendingAlerts)} />
      <Row label="Failed alerts (24 h)" value={String(data.failedAlertsLast24Hours)} ok={data.failedAlertsLast24Hours === 0} />
      <Row label="Ongoing incidents" value={String(data.ongoingIncidents)} />
      <Row label="Email (SMTP)" value={data.emailConfigured ? 'Configured' : 'Not configured'} ok={data.emailConfigured} />
      <Row label="Billing (Stripe)" value={data.billingConfigured ? 'Configured' : 'Not configured'} ok={data.billingConfigured} />
    </ul>
  )
}

export default AdminHealthPage
