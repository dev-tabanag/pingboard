import api from '@/services/api'
import type { AlertChannel, AlertChannelType, QuietHours } from '@/types/alert'

const url = (workspaceId: string) => `/api/workspaces/${workspaceId}/alert-channels`

export async function getAlertChannels(workspaceId: string) {
  const { data } = await api.get<AlertChannel[]>(url(workspaceId))
  return data
}

export async function getQuietHours(workspaceId: string) {
  const { data } = await api.get<QuietHours>(`${url(workspaceId)}/quiet-hours`)
  return data
}

export async function setQuietHours(workspaceId: string, quietHours: QuietHours) {
  const { data } = await api.put<QuietHours>(`${url(workspaceId)}/quiet-hours`, quietHours)
  return data
}

export async function createAlertChannel(workspaceId: string, type: AlertChannelType, target: string) {
  const { data } = await api.post<AlertChannel>(url(workspaceId), { type, target })
  return data
}

export async function setAlertChannelActive(workspaceId: string, channelId: string, isActive: boolean) {
  const { data } = await api.put<AlertChannel>(`${url(workspaceId)}/${channelId}`, { isActive })
  return data
}

export async function deleteAlertChannel(workspaceId: string, channelId: string) {
  await api.delete(`${url(workspaceId)}/${channelId}`)
}

export async function testAlertChannel(workspaceId: string, channelId: string) {
  await api.post(`${url(workspaceId)}/${channelId}/test`)
}
