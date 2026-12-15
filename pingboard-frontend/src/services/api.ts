import axios, { isAxiosError, type InternalAxiosRequestConfig } from 'axios'
import type { AuthResponse } from '@/types/auth'
import {
  clearSession,
  notifySignedOut,
  readSession,
  saveSession,
} from '@/services/session'

// Empty by default: requests go to the same origin and the Vite dev server proxies /api to the backend.
const baseURL = import.meta.env.VITE_API_URL ?? ''

const api = axios.create({ baseURL })

type RetriableConfig = InternalAxiosRequestConfig & { _retry?: boolean }

api.interceptors.request.use((config) => {
  const session = readSession()
  if (session) {
    config.headers.Authorization = `Bearer ${session.accessToken}`
  }
  return config
})

// Refresh tokens are single use, so only one refresh may run at a time.
let refreshing: Promise<string> | null = null

async function refreshAccessToken(): Promise<string> {
  const session = readSession()
  if (!session) throw new Error('No session to refresh')

  // Plain axios (not `api`) so this call skips the interceptors above.
  const { data } = await axios.post<AuthResponse>(`${baseURL}/api/auth/refresh`, {
    refreshToken: session.refreshToken,
  })
  saveSession(data)
  return data.accessToken
}

api.interceptors.response.use(
  (response) => response,
  async (error: unknown) => {
    if (!isAxiosError(error) || !error.config) throw error

    const original = error.config as RetriableConfig
    const isAuthCall = original.url?.startsWith('/api/auth/') ?? false

    if (error.response?.status !== 401 || original._retry || isAuthCall || !readSession()) {
      throw error
    }

    original._retry = true
    try {
      refreshing ??= refreshAccessToken().finally(() => {
        refreshing = null
      })
      const accessToken = await refreshing
      original.headers.Authorization = `Bearer ${accessToken}`
      return api(original)
    } catch (refreshError) {
      // Only end the session when the server rejected the refresh token, not on a network blip.
      if (isAxiosError(refreshError) && refreshError.response) {
        clearSession()
        notifySignedOut()
      }
      throw error
    }
  },
)

export default api
