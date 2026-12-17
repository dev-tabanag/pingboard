import { Navigate, Outlet, useSearchParams } from 'react-router'
import { useAuth } from '@/hooks/use-auth'
import { getPostAuthPath } from '@/lib/invite'

// Login and register are for signed-out visitors; signed-in users go to their dashboard,
// or back to the invitation they were in the middle of accepting.
export default function GuestRoute() {
  const { user } = useAuth()
  const invite = useSearchParams()[0].get('invite')
  return user ? <Navigate to={getPostAuthPath(invite)} replace /> : <Outlet />
}
