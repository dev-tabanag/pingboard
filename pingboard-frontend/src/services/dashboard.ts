import api from '@/services/api'
import type { Dashboard } from '@/types/dashboard'

export async function getDashboard(workspaceId: string) {
  const { data } = await api.get<Dashboard>(`/api/workspaces/${workspaceId}/dashboard`)
  return data
}
