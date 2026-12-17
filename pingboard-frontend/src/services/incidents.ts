import api from '@/services/api'
import type { IncidentDetail, IncidentList, IncidentStatusFilter } from '@/types/incident'

const incidentsPath = (workspaceId: string) => `/api/workspaces/${workspaceId}/incidents`

export type IncidentsQuery = {
  status: IncidentStatusFilter
  // Only the incidents of this monitor.
  monitorId?: string
  limit: number
}

export async function getIncidents(workspaceId: string, { status, monitorId, limit }: IncidentsQuery) {
  const { data } = await api.get<IncidentList>(incidentsPath(workspaceId), { params: { status, monitorId, limit } })
  return data
}

export async function getIncident(workspaceId: string, incidentId: string) {
  const { data } = await api.get<IncidentDetail>(`${incidentsPath(workspaceId)}/${incidentId}`)
  return data
}
