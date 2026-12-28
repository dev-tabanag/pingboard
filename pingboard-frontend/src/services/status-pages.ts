import axios from 'axios'

import api from '@/services/api'
import type { PublicStatusPage, StatusPage, StatusPageRequest } from '@/types/status-page'

const url = (workspaceId: string) => `/api/workspaces/${workspaceId}/status-pages`

export async function getStatusPages(workspaceId: string) {
  const { data } = await api.get<StatusPage[]>(url(workspaceId))
  return data
}

export async function getStatusPagePreview(workspaceId: string, statusPageId: string) {
  const { data } = await api.get<PublicStatusPage>(`${url(workspaceId)}/${statusPageId}/preview`)
  return data
}

export async function createStatusPage(workspaceId: string, request: StatusPageRequest) {
  const { data } = await api.post<StatusPage>(url(workspaceId), request)
  return data
}

export async function updateStatusPage(workspaceId: string, statusPageId: string, request: StatusPageRequest) {
  const { data } = await api.put<StatusPage>(`${url(workspaceId)}/${statusPageId}`, request)
  return data
}

export async function deleteStatusPage(workspaceId: string, statusPageId: string) {
  await api.delete(`${url(workspaceId)}/${statusPageId}`)
}

// Plain axios: visitors are anonymous, so no token is sent and there is no session to refresh.
export async function getPublicStatusPage(slug: string) {
  const { data } = await axios.get<PublicStatusPage>(
    `${import.meta.env.VITE_API_URL ?? ''}/api/status/${encodeURIComponent(slug)}`,
  )
  return data
}
