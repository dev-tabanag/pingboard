import api from '@/services/api'
import type { MaintenanceRequest, MaintenanceWindow } from '@/types/maintenance'

const url = (workspaceId: string) => `/api/workspaces/${workspaceId}/maintenance-windows`

export async function getMaintenanceWindows(workspaceId: string) {
  const { data } = await api.get<MaintenanceWindow[]>(url(workspaceId))
  return data
}

export async function createMaintenanceWindow(workspaceId: string, request: MaintenanceRequest) {
  const { data } = await api.post<MaintenanceWindow>(url(workspaceId), request)
  return data
}

export async function deleteMaintenanceWindow(workspaceId: string, windowId: string) {
  await api.delete(`${url(workspaceId)}/${windowId}`)
}
