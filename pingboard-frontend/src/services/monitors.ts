import api from '@/services/api'
import type { MonitorChecks, MonitorRequest, WorkspaceMonitor } from '@/types/monitor'
import type { MonitorStats, StatsRange } from '@/types/stats'

const monitorsPath = (workspaceId: string) => `/api/workspaces/${workspaceId}/monitors`

export async function getMonitors(workspaceId: string) {
  const { data } = await api.get<WorkspaceMonitor[]>(monitorsPath(workspaceId))
  return data
}

export async function getMonitorChecks(workspaceId: string, monitorId: string) {
  const { data } = await api.get<MonitorChecks>(`${monitorsPath(workspaceId)}/${monitorId}/checks`)
  return data
}

export async function getMonitorStats(workspaceId: string, monitorId: string, range: StatsRange) {
  const { data } = await api.get<MonitorStats>(`${monitorsPath(workspaceId)}/${monitorId}/stats`, { params: { range } })
  return data
}

export async function createMonitor(workspaceId: string, request: MonitorRequest) {
  const { data } = await api.post<WorkspaceMonitor>(monitorsPath(workspaceId), request)
  return data
}

export async function updateMonitor(workspaceId: string, monitorId: string, request: MonitorRequest) {
  const { data } = await api.put<WorkspaceMonitor>(`${monitorsPath(workspaceId)}/${monitorId}`, request)
  return data
}

export async function deleteMonitor(workspaceId: string, monitorId: string) {
  await api.delete(`${monitorsPath(workspaceId)}/${monitorId}`)
}

export async function setMonitorActive(workspaceId: string, monitorId: string, isActive: boolean) {
  const { data } = await api.post<WorkspaceMonitor>(
    `${monitorsPath(workspaceId)}/${monitorId}/${isActive ? 'resume' : 'pause'}`,
  )
  return data
}
