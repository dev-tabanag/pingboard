import { lazy, Suspense } from 'react'
import { Navigate, Route, Routes } from 'react-router'
import AppLayout from '@/components/app-layout'
import GuestRoute from '@/components/guest-route'
import ProtectedRoute from '@/components/protected-route'
import LoginPage from '@/pages/auth/LoginPage'
import RegisterPage from '@/pages/auth/RegisterPage'
import AccountPage from '@/pages/AccountPage'
import DashboardPage from '@/pages/DashboardPage'
import DeploysPage from '@/pages/DeploysPage'
import HomePage from '@/pages/HomePage'
import IncidentsPage from '@/pages/IncidentsPage'
import MonitorsPage from '@/pages/MonitorsPage'
import StatusPagesPage from '@/pages/StatusPagesPage'
import TeamPage from '@/pages/TeamPage'

// Loaded on demand so the charting library only downloads when a monitor is opened.
const MonitorDetailPage = lazy(() => import('@/pages/MonitorDetailPage'))

const App = () => {
  return (
    <Routes>
      <Route path="/" element={<HomePage />} />

      {/* Signed-out visitors only */}
      <Route element={<GuestRoute />}>
        <Route path="/login" element={<LoginPage />} />
        <Route path="/register" element={<RegisterPage />} />
      </Route>

      {/* Signed-in users only */}
      <Route element={<ProtectedRoute />}>
        <Route element={<AppLayout />}>
          <Route path="/dashboard" element={<DashboardPage />} />
          <Route path="/monitors" element={<MonitorsPage />} />
          <Route
            path="/monitors/:id"
            element={
              <Suspense fallback={null}>
                <MonitorDetailPage />
              </Suspense>
            }
          />
          <Route path="/incidents" element={<IncidentsPage />} />
          <Route path="/deploys" element={<DeploysPage />} />
          <Route path="/status-pages" element={<StatusPagesPage />} />
          <Route path="/team" element={<TeamPage />} />
          <Route path="/account" element={<AccountPage />} />
        </Route>
      </Route>

      <Route path="*" element={<Navigate to="/" replace />} />
    </Routes>
  )
}

export default App
