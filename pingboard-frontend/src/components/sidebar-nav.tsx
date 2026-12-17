import type { ComponentType } from 'react'
import { NavLink } from 'react-router'
import { Activity, Building2, Globe, LayoutDashboard, Rocket, Settings, TriangleAlert, Users } from 'lucide-react'

import WorkspaceSwitcher from '@/components/workspace-switcher'

type NavItem = {
  label: string
  to: string
  icon: ComponentType<{ className?: string }>
}

// Add new app pages to MAIN_LINKS; they also need a route in App.tsx.
const MAIN_LINKS: NavItem[] = [
  { label: 'Dashboard', to: '/dashboard', icon: LayoutDashboard },
  { label: 'Monitors', to: '/monitors', icon: Activity },
  { label: 'Incidents', to: '/incidents', icon: TriangleAlert },
  { label: 'Deploys', to: '/deploys', icon: Rocket },
  { label: 'Status pages', to: '/status-pages', icon: Globe },
  { label: 'Team', to: '/team', icon: Users },
]

// Pinned to the bottom of the sidebar.
const SECONDARY_LINKS: NavItem[] = [
  { label: 'Workspace settings', to: '/workspace', icon: Building2 },
  { label: 'Account settings', to: '/account', icon: Settings },
]

const SidebarLink = ({ item, onNavigate }: { item: NavItem; onNavigate?: () => void }) => (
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
  </NavLink>
)

// Navigation links shared by the desktop sidebar and the mobile menu.
// `onNavigate` lets the mobile menu close itself after a link is chosen.
const SidebarNav = ({ onNavigate }: { onNavigate?: () => void }) => {
  return (
    <nav aria-label="Main" className="flex flex-1 flex-col gap-1 px-3 py-4">
      <WorkspaceSwitcher onNavigate={onNavigate} />

      {MAIN_LINKS.map((item) => (
        <SidebarLink key={item.to} item={item} onNavigate={onNavigate} />
      ))}

      <div className="mt-auto flex flex-col gap-1 border-t border-border pt-4">
        {SECONDARY_LINKS.map((item) => (
          <SidebarLink key={item.to} item={item} onNavigate={onNavigate} />
        ))}
      </div>
    </nav>
  )
}

export default SidebarNav
