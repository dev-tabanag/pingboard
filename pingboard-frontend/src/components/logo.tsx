import { Link } from 'react-router'

// `to` is the homepage by default; the logged-in app points it at the dashboard.
export default function Logo({ to = '/' }: { to?: string }) {
  return (
    <Link to={to} className="inline-flex items-center gap-2 text-base font-semibold tracking-tight">
      <span aria-hidden className="size-2.5 rounded-full bg-up" />
      PingBoard
    </Link>
  )
}
