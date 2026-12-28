import axios from 'axios'
import { clearAdminSession, notifyAdminExpired, readAdminSession } from '@/services/admin-session'
import type {
  AdminAuditEntry,
  AdminHealth,
  AdminOverview,
  AdminPage,
  AdminPlan,
  AdminUser,
  AdminWorkspace,
} from '@/types/admin'

// Same server as `api`, but it sends the admin token. If the server refuses it, the admin gate asks for a new code.
const api = axios.create({ baseURL: import.meta.env.VITE_API_URL ?? '' })

api.interceptors.request.use((config) => {
  const session = readAdminSession()
  if (session) config.headers.Authorization = `Bearer ${session.accessToken}`
  return config
})

api.interceptors.response.use(
  (response) => response,
  (error: unknown) => {
    if (axios.isAxiosError(error) && (error.response?.status === 401 || error.response?.status === 403)) {
      clearAdminSession()
      notifyAdminExpired()
    }
    throw error
  },
)

export const PAGE_SIZE = 25

export async function getAdminOverview() {
  return (await api.get<AdminOverview>('/api/admin/overview')).data
}

export async function getAdminUsers(search: string, offset: number) {
  return (await api.get<AdminPage<AdminUser>>('/api/admin/users', { params: { search, limit: PAGE_SIZE, offset } })).data
}

export async function setUserSuspended(userId: string, suspended: boolean) {
  return (await api.post<AdminUser>(`/api/admin/users/${userId}/${suspended ? 'suspend' : 'unsuspend'}`)).data
}

export async function getAdminWorkspaces(search: string, offset: number) {
  return (await api.get<AdminPage<AdminWorkspace>>('/api/admin/workspaces', { params: { search, limit: PAGE_SIZE, offset } })).data
}

export async function setWorkspacePlan(workspaceId: string, planId: string, reason: string) {
  return (await api.put<AdminWorkspace>(`/api/admin/workspaces/${workspaceId}/plan`, { planId, reason: reason || null })).data
}

export async function getAdminPlans() {
  return (await api.get<AdminPlan[]>('/api/admin/plans')).data
}

export async function getAdminHealth() {
  return (await api.get<AdminHealth>('/api/admin/health')).data
}

export async function getAdminAuditLog(offset: number) {
  return (await api.get<AdminPage<AdminAuditEntry>>('/api/admin/audit-log', { params: { limit: 50, offset } })).data
}
