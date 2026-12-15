import { Navigate, Outlet } from 'react-router'
import { useAuth } from '@/hooks/use-auth'

// Login and register are for signed-out visitors; signed-in users go to their dashboard.
export default function GuestRoute() {
  const { user } = useAuth()
  return user ? <Navigate to="/dashboard" replace /> : <Outlet />
}
