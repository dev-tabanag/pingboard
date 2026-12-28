import type { TableQuery } from '@/hooks/use-table-state'
import api from '@/services/api'
import type {
  AdminAuditEntry,
  AdminHealth,
  AdminIncident,
  AdminOverview,
  AdminPage,
  AdminPlan,
  AdminUser,
  AdminUserDetail,
  AdminWorkspace,
} from '@/types/admin'

// The query-string of a table request. Empty values are left out.
const listParams = (query: TableQuery) => ({
  search: query.search || undefined,
  sort: query.sort || undefined,
  dir: query.sort ? query.dir : undefined,
  filter: query.filter || undefined,
  limit: query.limit,
  offset: query.offset,
})

export async function getAdminOverview() {
  return (await api.get<AdminOverview>('/api/admin/overview')).data
}

export async function getAdminUsers(query: TableQuery) {
  return (await api.get<AdminPage<AdminUser>>('/api/admin/users', { params: listParams(query) })).data
}

export async function getAdminUser(userId: string) {
  return (await api.get<AdminUserDetail>(`/api/admin/users/${userId}`)).data
}

export async function setUserAdmin(userId: string, isAdmin: boolean) {
  return (await api.post<AdminUser>(`/api/admin/users/${userId}/${isAdmin ? 'make-admin' : 'remove-admin'}`)).data
}

export async function setUserSuspended(userId: string, suspended: boolean) {
  return (await api.post<AdminUser>(`/api/admin/users/${userId}/${suspended ? 'suspend' : 'unsuspend'}`)).data
}

export async function getAdminWorkspaces(query: TableQuery) {
  return (await api.get<AdminPage<AdminWorkspace>>('/api/admin/workspaces', { params: listParams(query) })).data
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

export async function getAdminIncidents(query: TableQuery) {
  return (await api.get<AdminPage<AdminIncident>>('/api/admin/incidents', { params: listParams(query) })).data
}

export async function getAdminAuditLog(query: TableQuery) {
  return (await api.get<AdminPage<AdminAuditEntry>>('/api/admin/audit-log', { params: listParams(query) })).data
}
