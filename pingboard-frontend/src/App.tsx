import { lazy, Suspense } from 'react'
import { Navigate, Route, Routes } from 'react-router'
import AdminRoute from '@/components/admin-route'
import AppLayout from '@/components/app-layout'
import GuestRoute from '@/components/guest-route'
import { LiveUpdatesProvider } from '@/components/live-updates-provider'
import ProtectedRoute from '@/components/protected-route'
import RequireWorkspace from '@/components/require-workspace'
import LoginPage from '@/pages/auth/LoginPage'
import RegisterPage from '@/pages/auth/RegisterPage'
import AccountPage from '@/pages/AccountPage'
import MaintenancePage from '@/pages/MaintenancePage'
import AlertsPage from '@/pages/AlertsPage'
import BillingPage from '@/pages/BillingPage'
import CreateWorkspacePage from '@/pages/CreateWorkspacePage'
import DemoCheckoutPage from '@/pages/DemoCheckoutPage'
import DashboardPage from '@/pages/DashboardPage'
import DeploysPage from '@/pages/DeploysPage'
import HomePage from '@/pages/HomePage'
import IncidentDetailPage from '@/pages/IncidentDetailPage'
import IncidentsPage from '@/pages/IncidentsPage'
import InvitePage from '@/pages/InvitePage'
import MonitorsPage from '@/pages/MonitorsPage'
import PublicStatusPage from '@/pages/PublicStatusPage'
import StatusPagesPage from '@/pages/StatusPagesPage'
import TeamPage from '@/pages/TeamPage'
import WorkspaceSettingsPage from '@/pages/WorkspaceSettingsPage'

// The admin console is its own app inside the app: customers never download it.
const AdminShell = lazy(() => import('@/components/admin/admin-shell'))
const AdminAuditPage = lazy(() => import('@/pages/admin/AdminAuditPage'))
const AdminHealthPage = lazy(() => import('@/pages/admin/AdminHealthPage'))
const AdminIncidentsPage = lazy(() => import('@/pages/admin/AdminIncidentsPage'))
const AdminOverviewPage = lazy(() => import('@/pages/admin/AdminOverviewPage'))
const AdminPlansPage = lazy(() => import('@/pages/admin/AdminPlansPage'))
const AdminUserDetailPage = lazy(() => import('@/pages/admin/AdminUserDetailPage'))
const AdminUsersPage = lazy(() => import('@/pages/admin/AdminUsersPage'))
const AdminWorkspacesPage = lazy(() => import('@/pages/admin/AdminWorkspacesPage'))

// Loaded on demand so the charting library only downloads when a monitor is opened.
const MonitorDetailPage = lazy(() => import('@/pages/MonitorDetailPage'))

const App = () => {
  return (
    <Routes>
      <Route path="/" element={<HomePage />} />

      {/* What a workspace shares with its own customers. Works signed in or out. */}
      <Route path="/status/:slug" element={<PublicStatusPage />} />

      {/* Opened from the invitation email. Works signed in or out. */}
      <Route path="/invite" element={<InvitePage />} />

      {/* Signed-out visitors only */}
      <Route element={<GuestRoute />}>
        <Route path="/login" element={<LoginPage />} />
        <Route path="/register" element={<RegisterPage />} />
      </Route>

      {/* Signed-in users only */}
      <Route element={<ProtectedRoute />}>
        <Route path="/workspaces/new" element={<CreateWorkspacePage />} />

        {/* The owner's console: its own shell, nothing of the customer side. Super admins only. */}
        <Route
          element={
            <Suspense fallback={null}>
              <AdminRoute />
            </Suspense>
          }
        >
          <Route path="/admin" element={<AdminShell />}>
            <Route index element={<AdminOverviewPage />} />
            <Route path="users" element={<AdminUsersPage />} />
            <Route path="users/:userId" element={<AdminUserDetailPage />} />
            <Route path="workspaces" element={<AdminWorkspacesPage />} />
            <Route path="incidents" element={<AdminIncidentsPage />} />
            <Route path="plans" element={<AdminPlansPage />} />
            <Route path="health" element={<AdminHealthPage />} />
            <Route path="audit" element={<AdminAuditPage />} />
          </Route>
        </Route>

        <Route
          element={
            <LiveUpdatesProvider>
              <AppLayout />
            </LiveUpdatesProvider>
          }
        >
          <Route path="/account" element={<AccountPage />} />

          {/* Pages that show workspace data: a user without a workspace is sent to create one first */}
          <Route element={<RequireWorkspace />}>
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
            <Route path="/incidents/:id" element={<IncidentDetailPage />} />
            <Route path="/alerts" element={<AlertsPage />} />
            <Route path="/maintenance" element={<MaintenancePage />} />
            <Route path="/deploys" element={<DeploysPage />} />
            <Route path="/status-pages" element={<StatusPagesPage />} />
            <Route path="/team" element={<TeamPage />} />
            <Route path="/workspace" element={<WorkspaceSettingsPage />} />
            <Route path="/billing" element={<BillingPage />} />
            <Route path="/billing/demo-checkout" element={<DemoCheckoutPage />} />
          </Route>
        </Route>
      </Route>

      <Route path="*" element={<Navigate to="/" replace />} />
    </Routes>
  )
}

export default App
