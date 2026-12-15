import { Link } from 'react-router'
import Logo from '@/components/logo'
import ThemeMenu from '@/components/theme-menu'
import UserMenu from '@/components/user-menu'
import { Button } from '@/components/ui/button'
import { useAuth } from '@/hooks/use-auth'

const NAV_LINKS = [
  { label: 'Features', href: '#features' },
  { label: 'How it works', href: '#how-it-works' },
  { label: 'Pricing', href: '#pricing' },
  { label: 'FAQ', href: '#faq' },
]

// Header of the public homepage.
export default function SiteHeader() {
  const { user } = useAuth()

  return (
    <header className="sticky top-0 z-40 border-b border-border/70 bg-background/80 backdrop-blur-md">
      <div className="mx-auto flex h-16 max-w-5xl items-center justify-between px-6">
        <div className="flex items-center gap-10">
          <Logo />
          <nav aria-label="Main" className="hidden items-center gap-6 text-sm text-muted-foreground md:flex">
            {NAV_LINKS.map((link) => (
              <a key={link.href} href={link.href} className="transition-colors hover:text-foreground">
                {link.label}
              </a>
            ))}
          </nav>
        </div>

        {user ? (
          <div className="flex items-center gap-2">
            <Button variant="ghost" className="hidden h-9 px-3 sm:inline-flex" render={<Link to="/dashboard" />} nativeButton={false}>
              Dashboard
            </Button>
            <ThemeMenu />
            <UserMenu />
          </div>
        ) : (
          <div className="flex items-center gap-1">
            <ThemeMenu />
            <Button variant="ghost" className="h-9 px-3" render={<Link to="/login" />} nativeButton={false}>
              Log in
            </Button>
            <Button className="h-9 px-3.5" render={<Link to="/register" />} nativeButton={false}>
              Get started
            </Button>
          </div>
        )}
      </div>
    </header>
  )
}
