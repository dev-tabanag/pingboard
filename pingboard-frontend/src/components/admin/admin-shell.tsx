import { useState } from 'react'
import { Link, NavLink, Outlet } from 'react-router'
import { ArrowLeft, Building2, CreditCard, HeartPulse, LayoutDashboard, LogOut, Menu, ScrollText, TriangleAlert, Users } from 'lucide-react'

import Logo from '@/components/logo'
import ThemeMenu from '@/components/theme-menu'
import { Button } from '@/components/ui/button'
import { Drawer, DrawerContent, DrawerTitle } from '@/components/ui/drawer'
import { useAuth } from '@/hooks/use-auth'

const LINKS = [
  { label: 'Overview', to: '/admin', icon: LayoutDashboard, end: true },
  { label: 'Users', to: '/admin/users', icon: Users },
  { label: 'Workspaces', to: '/admin/workspaces', icon: Building2 },
  { label: 'Incidents', to: '/admin/incidents', icon: TriangleAlert },
  { label: 'Plans', to: '/admin/plans', icon: CreditCard },
  { label: 'System health', to: '/admin/health', icon: HeartPulse },
  { label: 'Audit log', to: '/admin/audit', icon: ScrollText },
]

const AdminNav = ({ onNavigate }: { onNavigate?: () => void }) => {
  const { user, signOut } = useAuth()

  return (
    <nav aria-label="Admin" className="flex flex-1 flex-col gap-1 px-3 py-4">
      {LINKS.map((item) => (
        <NavLink
          key={item.to}
          to={item.to}
          end={item.end}
          onClick={onNavigate}
          className={({ isActive }) =>
            `flex items-center gap-3 rounded-lg px-3 py-2 text-sm transition-colors ${
              isActive ? 'bg-muted font-medium text-foreground' : 'text-muted-foreground hover:bg-muted/60 hover:text-foreground'
            }`
          }
        >
          <item.icon className="size-4 shrink-0" />
          {item.label}
        </NavLink>
      ))}

      <div className="mt-auto flex flex-col gap-1 border-t border-border pt-4">
        <Link
          to="/dashboard"
          onClick={onNavigate}
          className="flex items-center gap-3 rounded-lg px-3 py-2 text-sm text-muted-foreground transition-colors hover:bg-muted/60 hover:text-foreground"
        >
          <ArrowLeft className="size-4 shrink-0" />
          Back to PingBoard
        </Link>
        <button
          type="button"
          onClick={() => signOut()}
          className="flex items-center gap-3 rounded-lg px-3 py-2 text-left text-sm text-muted-foreground transition-colors hover:bg-muted/60 hover:text-foreground"
        >
          <LogOut className="size-4 shrink-0" />
          Log out
        </button>
        {user && <p className="truncate px-3 pt-2 text-xs text-muted-foreground">{user.email}</p>}
      </div>
    </nav>
  )
}

const Brand = () => (
  <div className="flex items-center gap-2">
    <Logo to="/admin" />
    <span className="rounded-md bg-foreground px-1.5 py-0.5 text-[10px] font-semibold uppercase tracking-wider text-background">Admin</span>
  </div>
)

// The shell of the admin console. It is its own app inside the app: nothing of the customer side (no workspace
// switcher, no monitors menu), only what the owner of PingBoard needs.
const AdminShell = () => {
  const [isMenuOpen, setIsMenuOpen] = useState(false)

  return (
    <div className="min-h-[100dvh] bg-background text-foreground">
      <aside className="fixed inset-y-0 left-0 z-30 hidden w-60 flex-col border-r border-border bg-card lg:flex">
        <div className="flex h-16 shrink-0 items-center border-b border-border px-6">
          <Brand />
        </div>
        <AdminNav />
      </aside>

      <Drawer open={isMenuOpen} onOpenChange={setIsMenuOpen} swipeDirection="left">
        <DrawerContent>
          <DrawerTitle className="sr-only">Admin menu</DrawerTitle>
          <div className="flex h-16 shrink-0 items-center border-b border-border px-6">
            <Brand />
          </div>
          <AdminNav onNavigate={() => setIsMenuOpen(false)} />
        </DrawerContent>
      </Drawer>

      <div className="lg:pl-60">
        <header className="sticky top-0 z-20 flex h-16 items-center justify-between border-b border-border bg-background/80 px-4 backdrop-blur-md sm:px-6 lg:justify-end lg:px-10">
          <div className="flex items-center gap-2 lg:hidden">
            <Button type="button" variant="ghost" size="icon" aria-label="Open menu" onClick={() => setIsMenuOpen(true)} className="size-9">
              <Menu className="size-5" />
            </Button>
            <Brand />
          </div>
          <ThemeMenu />
        </header>

        <main className="mx-auto max-w-7xl px-4 py-8 sm:px-6 lg:px-10">
          <Outlet />
        </main>
      </div>
    </div>
  )
}

export default AdminShell
