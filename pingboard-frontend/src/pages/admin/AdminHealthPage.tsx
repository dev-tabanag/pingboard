import { CircleAlert, CircleCheck, CircleMinus, RefreshCw } from 'lucide-react'

import { AdminCard, Badge, ErrorText, Loading, PageTitle } from '@/components/admin/admin-ui'
import { Button } from '@/components/ui/button'
import { useAdminHealthQuery } from '@/hooks/use-admin'
import { getErrorMessage } from '@/lib/api-error'
import { formatTimeAgo } from '@/lib/format'

// ok: true = healthy, false = needs attention, undefined = just information.
type Check = { label: string; value: string; ok?: boolean; hint: string }
type Group = { title: string; description: string; checks: Check[] }

const StatusIcon = ({ ok }: { ok?: boolean }) =>
  ok === undefined ? (
    <CircleMinus aria-hidden className="size-5 shrink-0 text-muted-foreground" />
  ) : ok ? (
    <CircleCheck aria-hidden className="size-5 shrink-0 text-up" />
  ) : (
    <CircleAlert aria-hidden className="size-5 shrink-0 text-down" />
  )

const AdminHealthPage = () => {
  const health = useAdminHealthQuery()

  if (health.isPending) return <Loading />
  if (health.isError) return <ErrorText message={getErrorMessage(health.error)} />

  const data = health.data
  const groups: Group[] = [
    {
      title: 'Core services',
      description: 'What keeps the monitoring running.',
      checks: [
        { label: 'Database', value: data.databaseOk ? 'Connected' : 'Unreachable', ok: data.databaseOk, hint: 'PostgreSQL connection' },
        {
          label: 'Monitor worker',
          value: data.overdueMonitors === 0 ? 'On schedule' : `${data.overdueMonitors} overdue`,
          ok: data.overdueMonitors === 0,
          hint: `Last check ${data.lastCheckAt ? formatTimeAgo(data.lastCheckAt) : 'never'}. ${data.monitorsCheckedLastHour} of ${data.activeMonitors} active monitors checked in the last hour.`,
        },
        { label: 'Ongoing incidents', value: String(data.ongoingIncidents), hint: 'Across all workspaces right now' },
      ],
    },
    {
      title: 'Alert delivery',
      description: 'Messages waiting to go out, and the ones that failed.',
      checks: [
        { label: 'Alerts waiting', value: String(data.pendingAlerts), ok: data.pendingAlerts < 50, hint: 'Queued or waiting to retry' },
        { label: 'Failed alerts (24 h)', value: String(data.failedAlertsLast24Hours), ok: data.failedAlertsLast24Hours === 0, hint: 'Gave up after all retries' },
      ],
    },
    {
      title: 'Integrations',
      description: 'Outside services the app relies on.',
      checks: [
        {
          label: 'Email (SMTP)',
          value: data.emailConfigured ? 'Configured' : 'Not configured',
          ok: data.emailConfigured,
          hint: 'Invitations and email alerts',
        },
        {
          label: 'Billing',
          value: data.billingDemo ? 'Demo mode' : data.billingConfigured ? 'Stripe configured' : 'Not configured',
          ok: data.billingConfigured,
          hint: data.billingDemo ? 'Fake checkout, nothing is charged' : 'Checkout and the billing portal',
        },
      ],
    },
  ]

  const problems = groups.flatMap((group) => group.checks).filter((check) => check.ok === false)
  const allGood = problems.length === 0

  return (
    <>
      <PageTitle
        title="System health"
        description="Refreshes every 15 seconds."
        actions={
          <Button type="button" variant="outline" disabled={health.isFetching} onClick={() => health.refetch()} className="h-10 rounded-lg px-4">
            <RefreshCw aria-hidden className={`size-4 ${health.isFetching ? 'animate-spin' : ''}`} />
            Refresh
          </Button>
        }
      />

      {/* Overall status */}
      <section
        role="status"
        className={`mb-8 flex items-center gap-4 rounded-2xl border px-6 py-5 ${allGood ? 'border-up/30 bg-up/10' : 'border-down/30 bg-down/10'}`}
      >
        {allGood ? <CircleCheck aria-hidden className="size-8 shrink-0 text-up" /> : <CircleAlert aria-hidden className="size-8 shrink-0 text-down" />}
        <div>
          <h2 className="text-lg font-semibold">{allGood ? 'Everything is working' : `${problems.length} ${problems.length === 1 ? 'thing needs' : 'things need'} attention`}</h2>
          <p className="mt-0.5 text-sm text-muted-foreground">
            {allGood ? 'All checks passed.' : problems.map((problem) => problem.label).join(', ')}
            {' · '}Updated {formatTimeAgo(new Date(health.dataUpdatedAt).toISOString())}
          </p>
        </div>
      </section>

      {/* Groups */}
      <div className="grid gap-8">
        {groups.map((group) => (
          <section key={group.title} aria-labelledby={group.title}>
            <h2 id={group.title} className="font-semibold">
              {group.title}
            </h2>
            <p className="mb-3 mt-0.5 text-sm text-muted-foreground">{group.description}</p>

            <AdminCard>
              <ul className="divide-y divide-border">
                {group.checks.map((check) => (
                  <li key={check.label} className="flex items-center gap-4 px-5 py-4 sm:px-6 sm:py-5">
                    <StatusIcon ok={check.ok} />
                    <div className="min-w-0 flex-1">
                      <p className="font-medium">{check.label}</p>
                      <p className="mt-0.5 text-sm text-muted-foreground">{check.hint}</p>
                    </div>
                    <Badge tone={check.ok === undefined ? 'neutral' : check.ok ? 'good' : 'bad'}>{check.value}</Badge>
                  </li>
                ))}
              </ul>
            </AdminCard>
          </section>
        ))}
      </div>
    </>
  )
}

export default AdminHealthPage
