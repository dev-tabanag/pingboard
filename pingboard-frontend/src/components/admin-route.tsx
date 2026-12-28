import { Navigate, Outlet } from 'react-router'
import { useAuth } from '@/hooks/use-auth'

// The admin area is for the owner of the application. Everyone else goes back to the dashboard.
// The server checks this again on every request; this only keeps the pages out of sight.
export default function AdminRoute() {
  const { user } = useAuth()
  return user?.isPlatformAdmin ? <Outlet /> : <Navigate to="/dashboard" replace />
}
