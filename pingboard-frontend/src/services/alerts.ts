import api from '@/services/api'
import type { AlertChannel } from '@/types/alert'

const url = (workspaceId: string) => `/api/workspaces/${workspaceId}/alert-channels`

export async function getAlertChannels(workspaceId: string) {
  const { data } = await api.get<AlertChannel[]>(url(workspaceId))
  return data
}

export async function createAlertChannel(workspaceId: string, email: string) {
  const { data } = await api.post<AlertChannel>(url(workspaceId), { email })
  return data
}

export async function setAlertChannelActive(workspaceId: string, channelId: string, isActive: boolean) {
  const { data } = await api.put<AlertChannel>(`${url(workspaceId)}/${channelId}`, { isActive })
  return data
}

export async function deleteAlertChannel(workspaceId: string, channelId: string) {
  await api.delete(`${url(workspaceId)}/${channelId}`)
}
