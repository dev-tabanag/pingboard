import api from '@/services/api'
import { saveAdminSession } from '@/services/admin-session'

export type AdminTotpSetup = { secret: string; uri: string }
type AdminToken = { accessToken: string; expiresAt: string }

// These use the normal session: they are the step that trades an authenticator code for the admin token.
export async function getAdminTotpStatus() {
  const { data } = await api.get<{ enabled: boolean }>('/api/admin-auth/status')
  return data.enabled
}

export async function beginAdminTotpSetup() {
  const { data } = await api.post<AdminTotpSetup>('/api/admin-auth/setup')
  return data
}

export async function enableAdminTotp(code: string) {
  const { data } = await api.post<AdminToken>('/api/admin-auth/enable', { code })
  saveAdminSession(data)
}

export async function signInToAdmin(code: string) {
  const { data } = await api.post<AdminToken>('/api/admin-auth/token', { code })
  saveAdminSession(data)
}
