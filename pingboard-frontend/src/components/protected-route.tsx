import { Navigate, Outlet } from 'react-router'
import { useAuth } from '@/hooks/use-auth'

// Pages inside the app need a signed-in user; everyone else goes to the login page.
export default function ProtectedRoute() {
  const { user, notice } = useAuth()
  return user ? <Outlet /> : <Navigate to="/login" replace state={notice ? { notice } : undefined} />
}
