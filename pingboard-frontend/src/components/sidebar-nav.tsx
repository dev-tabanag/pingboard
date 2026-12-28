import type { ComponentType } from 'react'
import { NavLink } from 'react-router'
import { Activity, Bell, Building2, CreditCard, ShieldCheck, Globe, LayoutDashboard, Rocket, Settings, TriangleAlert, Users, Wrench } from 'lucide-react'

import WorkspaceSwitcher from '@/components/workspace-switcher'
import { useAuth } from '@/hooks/use-auth'
import { useOngoingIncidentCountQuery } from '@/hooks/use-incidents'
import { useWorkspace } from '@/hooks/use-workspace'

type NavItem = {
  label: string
  to: string
  icon: ComponentType<{ className?: string }>
  // Only shown to owners and admins.
  managersOnly?: boolean
}

// Add new app pages to MAIN_LINKS; they also need a route in App.tsx.
const MAIN_LINKS: NavItem[] = [
  { label: 'Dashboard', to: '/dashboard', icon: LayoutDashboard },
  { label: 'Monitors', to: '/monitors', icon: Activity },
  { label: 'Incidents', to: '/incidents', icon: TriangleAlert },
  { label: 'Alerts', to: '/alerts', icon: Bell, managersOnly: true },
  { label: 'Maintenance', to: '/maintenance', icon: Wrench },
  { label: 'Deploys', to: '/deploys', icon: Rocket },
  { label: 'Status pages', to: '/status-pages', icon: Globe },
  { label: 'Team', to: '/team', icon: Users },
]

// Pinned to the bottom of the sidebar.
const SECONDARY_LINKS: NavItem[] = [
  { label: 'Billing', to: '/billing', icon: CreditCard, managersOnly: true },
  { label: 'Workspace settings', to: '/workspace', icon: Building2 },
  { label: 'Account settings', to: '/account', icon: Settings },
]

const ADMIN_LINK: NavItem = { label: 'Admin', to: '/admin', icon: ShieldCheck }

// `badge` is a small red count at the end of the row (hidden when it is 0).
const SidebarLink = ({ item, badge = 0, onNavigate }: { item: NavItem; badge?: number; onNavigate?: () => void }) => (
  <NavLink
    to={item.to}
    onClick={onNavigate}
    className={({ isActive }) =>
      `flex items-center gap-3 rounded-lg px-3 py-2 text-sm transition-colors ${
        isActive
          ? 'bg-muted font-medium text-foreground'
          : 'text-muted-foreground hover:bg-muted/60 hover:text-foreground'
      }`
    }
  >
    <item.icon className="size-4 shrink-0" />
    {item.label}
    {badge > 0 && (
      <span className="ml-auto rounded-full bg-down/10 px-2 py-0.5 text-xs font-medium text-down">
        {badge}
        <span className="sr-only"> ongoing</span>
      </span>
    )}
  </NavLink>
)

// Navigation links shared by the desktop sidebar and the mobile menu.
// `onNavigate` lets the mobile menu close itself after a link is chosen.
const SidebarNav = ({ onNavigate }: { onNavigate?: () => void }) => {
  const { activeWorkspace } = useWorkspace()
  const ongoingIncidents = useOngoingIncidentCountQuery(activeWorkspace?.id ?? '').data ?? 0
  const { user } = useAuth()
  const canManage = activeWorkspace?.role === 'Owner' || activeWorkspace?.role === 'Admin'

  return (
    <nav aria-label="Main" className="flex flex-1 flex-col gap-1 px-3 py-4">
      <WorkspaceSwitcher onNavigate={onNavigate} />

      {MAIN_LINKS.filter((item) => !item.managersOnly || canManage).map((item) => (
        <SidebarLink
          key={item.to}
          item={item}
          badge={item.to === '/incidents' ? ongoingIncidents : 0}
          onNavigate={onNavigate}
        />
      ))}

      <div className="mt-auto flex flex-col gap-1 border-t border-border pt-4">
        {user?.isPlatformAdmin && <SidebarLink item={ADMIN_LINK} onNavigate={onNavigate} />}
        {SECONDARY_LINKS.filter((item) => !item.managersOnly || canManage).map((item) => (
          <SidebarLink key={item.to} item={item} onNavigate={onNavigate} />
        ))}
      </div>
    </nav>
  )
}

export default SidebarNav
