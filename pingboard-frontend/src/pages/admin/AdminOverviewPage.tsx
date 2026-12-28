import { Link } from 'react-router'
import { Activity, Building2, TriangleAlert, Users } from 'lucide-react'
import type { ComponentType } from 'react'

import AdminBarChart from '@/components/admin/admin-bar-chart'
import { AdminCard, AdminTable, EmptyRow, ErrorText, Loading, PageTitle, Td, Th } from '@/components/admin/admin-ui'
import IncidentStatus from '@/components/admin/incident-status'
import { useAdminOverviewQuery } from '@/hooks/use-admin'
import { getErrorMessage } from '@/lib/api-error'
import { formatDate, formatTimeAgo, formatUptime } from '@/lib/format'

const shortDate = (iso: string) => new Date(`${iso}T00:00:00`).toLocaleDateString(undefined, { month: 'short', day: 'numeric' })

const Stat = ({ icon: Icon, label, value, note, bad }: { icon: ComponentType<{ className?: string }>; label: string; value: number; note: string; bad?: boolean }) => (
  <div className="rounded-2xl border border-border bg-card p-5">
    <div className="flex items-center justify-between text-muted-foreground">
      <p className="text-sm">{label}</p>
      <Icon className="size-4" />
    </div>
    <p className={`mt-2 text-3xl font-semibold tracking-tight ${bad && value > 0 ? 'text-down' : ''}`}>{value.toLocaleString()}</p>
    <p className="mt-1 text-xs text-muted-foreground">{note}</p>
  </div>
)

const AdminOverviewPage = () => {
  const overview = useAdminOverviewQuery()

  if (overview.isPending) return <Loading />
  if (overview.isError) return <ErrorText message={getErrorMessage(overview.error)} />

  const data = overview.data
  const totalChecks = data.checksByDay.reduce((sum, day) => sum + day.totalChecks, 0)
  const upChecks = data.checksByDay.reduce((sum, day) => sum + day.upChecks, 0)
  const planTotal = Math.max(1, data.workspaces)

  return (
    <>
      <PageTitle title="Overview" description="What is happening across the whole application." />

      <div className="grid gap-4 sm:grid-cols-2 xl:grid-cols-4">
        <Stat icon={Users} label="Users" value={data.users} note={`${data.usersLast7Days} new in 7 days · ${data.activeUsersLast7Days} active`} />
        <Stat icon={Building2} label="Workspaces" value={data.workspaces} note={`${data.paidWorkspaces} paying`} />
        <Stat icon={Activity} label="Monitors" value={data.monitors} note={`${data.activeMonitors} active`} />
        <Stat icon={TriangleAlert} label="Ongoing incidents" value={data.ongoingIncidents} note={`${data.incidentsLast24Hours} opened in the last 24 h`} bad />
      </div>

      <div className="mt-6 grid gap-6 lg:grid-cols-2">
        <AdminCard title="New users" description="Sign-ups per day, last 30 days">
          <AdminBarChart ariaLabel="New users per day" data={data.signupsByDay.map((d) => ({ label: shortDate(d.date), value: d.count }))} />
        </AdminCard>
        <AdminCard title="Incidents" description="Opened per day, last 30 days">
          <AdminBarChart ariaLabel="Incidents per day" color="var(--down)" data={data.incidentsByDay.map((d) => ({ label: shortDate(d.date), value: d.count }))} />
        </AdminCard>
        <AdminCard
          title="Checks"
          description={`Monitor checks per day, last 14 days${totalChecks > 0 ? ` · ${formatUptime((upChecks / totalChecks) * 100)} succeeded` : ''}`}
        >
          <AdminBarChart
            ariaLabel="Checks per day"
            color="var(--up)"
            data={data.checksByDay.map((d) => ({
              label: shortDate(d.date),
              value: d.totalChecks,
              note: d.totalChecks > 0 ? `${formatUptime((d.upChecks / d.totalChecks) * 100)} up` : undefined,
            }))}
          />
        </AdminCard>
        <AdminCard title="Workspaces by plan">
          <ul className="space-y-4 px-5 py-5">
            {data.workspacesByPlan.map((row) => (
              <li key={row.planName}>
                <div className="flex justify-between text-sm">
                  <span>{row.planName}</span>
                  <span className="tabular-nums text-muted-foreground">{row.count}</span>
                </div>
                <div className="mt-1.5 h-2 overflow-hidden rounded-full bg-muted">
                  <div className="h-full rounded-full bg-foreground" style={{ width: `${(row.count / planTotal) * 100}%` }} />
                </div>
              </li>
            ))}
            {data.workspacesByPlan.length === 0 && <li className="text-sm text-muted-foreground">No workspaces yet.</li>}
          </ul>
        </AdminCard>
      </div>

      <div className="mt-6 grid gap-6 xl:grid-cols-2">
        <AdminCard title="Newest users" actions={<Link to="/admin/users" className="text-sm text-muted-foreground underline-offset-4 hover:underline">All users</Link>}>
          <AdminTable label="Newest users">
            <thead>
              <tr>
                <Th>User</Th>
                <Th>Joined</Th>
                <Th>Last active</Th>
              </tr>
            </thead>
            <tbody>
              {data.recentUsers.map((user) => (
                <tr key={user.id}>
                  <Td>
                    <p className="font-medium">{user.fullName}</p>
                    <p className="text-xs text-muted-foreground">{user.email}</p>
                  </Td>
                  <Td className="whitespace-nowrap text-muted-foreground">{formatDate(user.createdAt)}</Td>
                  <Td className="whitespace-nowrap text-muted-foreground">{user.lastActiveAt ? formatTimeAgo(user.lastActiveAt) : 'Never'}</Td>
                </tr>
              ))}
              {data.recentUsers.length === 0 && <EmptyRow colSpan={3}>No users yet.</EmptyRow>}
            </tbody>
          </AdminTable>
        </AdminCard>

        <AdminCard title="Latest incidents" actions={<Link to="/admin/incidents" className="text-sm text-muted-foreground underline-offset-4 hover:underline">All incidents</Link>}>
          <AdminTable label="Latest incidents">
            <thead>
              <tr>
                <Th>Monitor</Th>
                <Th>Status</Th>
                <Th>Started</Th>
              </tr>
            </thead>
            <tbody>
              {data.recentIncidents.map((incident) => (
                <tr key={incident.id}>
                  <Td>
                    <p className="font-medium">{incident.monitorName}</p>
                    <p className="text-xs text-muted-foreground">{incident.workspaceName}</p>
                  </Td>
                  <Td>
                    <IncidentStatus incident={incident} />
                  </Td>
                  <Td className="whitespace-nowrap text-muted-foreground">{formatTimeAgo(incident.startedAt)}</Td>
                </tr>
              ))}
              {data.recentIncidents.length === 0 && <EmptyRow colSpan={3}>No incidents yet.</EmptyRow>}
            </tbody>
          </AdminTable>
        </AdminCard>
      </div>
    </>
  )
}

export default AdminOverviewPage
