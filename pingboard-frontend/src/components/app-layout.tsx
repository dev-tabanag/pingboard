import { useState } from 'react'
import { Outlet } from 'react-router'
import { Menu } from 'lucide-react'

import LiveIndicator from '@/components/live-indicator'
import Logo from '@/components/logo'
import SidebarNav from '@/components/sidebar-nav'
import ThemeMenu from '@/components/theme-menu'
import UserMenu from '@/components/user-menu'
import { Button } from '@/components/ui/button'
import { Drawer, DrawerContent, DrawerTitle } from '@/components/ui/drawer'

// Shell for every page a signed-in user sees: sidebar on desktop, a slide-in menu on mobile,
// and a slim top bar with the avatar menu.
const AppLayout = () => {
  const [isMenuOpen, setIsMenuOpen] = useState<boolean>(false)

  return (
    <div className="min-h-[100dvh] bg-background text-foreground">
      {/* Desktop sidebar */}
      <aside className="fixed inset-y-0 left-0 z-30 hidden w-60 flex-col border-r border-border bg-card lg:flex">
        <div className="flex h-16 shrink-0 items-center border-b border-border px-6">
          <Logo to="/dashboard" />
        </div>
        <SidebarNav />
      </aside>

      {/* Mobile menu */}
      <Drawer open={isMenuOpen} onOpenChange={setIsMenuOpen} swipeDirection="left">
        <DrawerContent>
          <DrawerTitle className="sr-only">Menu</DrawerTitle>
          <div className="flex h-16 shrink-0 items-center border-b border-border px-6">
            <Logo to="/dashboard" />
          </div>
          <SidebarNav onNavigate={() => setIsMenuOpen(false)} />
        </DrawerContent>
      </Drawer>

      <div className="lg:pl-60">
        {/* Top bar */}
        <header className="sticky top-0 z-20 flex h-16 items-center justify-between border-b border-border bg-background/80 px-4 backdrop-blur-md sm:px-6 lg:justify-end lg:px-10">
          <div className="flex items-center gap-2 lg:hidden">
            <Button
              type="button"
              variant="ghost"
              size="icon"
              aria-label="Open menu"
              onClick={() => setIsMenuOpen(true)}
              className="size-9"
            >
              <Menu className="size-5" />
            </Button>
            <Logo to="/dashboard" />
          </div>

          <div className="flex items-center gap-2">
            <LiveIndicator />
            <ThemeMenu />
            <UserMenu />
          </div>
        </header>

        {/* Page */}
        <main className="px-4 py-8 sm:px-6 lg:px-10 lg:py-10">
          <Outlet />
        </main>
      </div>
    </div>
  )
}

export default AppLayout
