import { NavLink, Outlet } from 'react-router'

import PageHeader from '@/components/page-header'

const TABS = [
  { label: 'Overview', to: '/admin', end: true },
  { label: 'Users', to: '/admin/users' },
  { label: 'Workspaces', to: '/admin/workspaces' },
  { label: 'Plans', to: '/admin/plans' },
  { label: 'System health', to: '/admin/health' },
  { label: 'Audit log', to: '/admin/audit' },
]

const AdminLayout = () => (
  <div className="mx-auto max-w-6xl">
    <PageHeader title="Admin" description="The whole PingBoard application. Every change here is written to the audit log." />

    <nav aria-label="Admin" className="mb-8 flex flex-wrap gap-1 border-b border-border">
      {TABS.map((tab) => (
        <NavLink
          key={tab.to}
          to={tab.to}
          end={tab.end}
          className={({ isActive }) =>
            `-mb-px border-b-2 px-3 py-2 text-sm transition-colors ${
              isActive ? 'border-foreground font-medium text-foreground' : 'border-transparent text-muted-foreground hover:text-foreground'
            }`
          }
        >
          {tab.label}
        </NavLink>
      ))}
    </nav>

    <Outlet />
  </div>
)

export default AdminLayout
