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

// Refresh tokens are single use (using one twice ends every session), so only one refresh may run at a time,
// in this tab and across tabs.
let refreshing: Promise<string> | null = null

// `staleToken` is the access token that needs replacing. If the stored one is already different, someone else (often
// another tab) has refreshed it, and it is used as is.
async function requestNewAccessToken(staleToken: string): Promise<string> {
  const session = readSession()
  if (!session) throw new Error('No session to refresh')
  if (session.accessToken !== staleToken) return session.accessToken

  try {
    // Plain axios (not `api`) so this call skips the interceptors above.
    const { data } = await axios.post<AuthResponse>(`${baseURL}/api/auth/refresh`, {
      refreshToken: session.refreshToken,
    })
    saveSession(data)
    return data.accessToken
  } catch (error) {
    // Only end the session when the server rejected the refresh token, not on a network blip.
    if (isAxiosError(error) && error.response) {
      clearSession()
      notifySignedOut()
    }
    throw error
  }
}

function refreshAccessToken(staleToken: string): Promise<string> {
  // `navigator.locks` makes the tabs take turns. It only exists on https and localhost.
  const run = (): Promise<string> =>
    navigator.locks
      ? navigator.locks.request('pingboard.refresh', () => requestNewAccessToken(staleToken))
      : requestNewAccessToken(staleToken)

  refreshing ??= run().finally(() => {
    refreshing = null
  })
  return refreshing
}

// Seconds-since-epoch expiry inside a JWT, in milliseconds.
function getExpiryMs(token: string): number {
  const payload = token.split('.')[1].replace(/-/g, '+').replace(/_/g, '/')
  return (JSON.parse(atob(payload)) as { exp: number }).exp * 1000
}

// An access token that is good for at least a little longer, for connections that don't go through `api`
// (the live updates). Returns an empty string when signed out.
export async function getFreshAccessToken(): Promise<string> {
  const session = readSession()
  if (!session) return ''

  const isExpiring = getExpiryMs(session.accessToken) - Date.now() < 30_000
  return isExpiring ? refreshAccessToken(session.accessToken) : session.accessToken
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
    // The token this request was sent with, which the server just rejected.
    const staleToken = String(original.headers.Authorization).replace('Bearer ', '')
    let accessToken: string
    try {
      accessToken = await refreshAccessToken(staleToken)
    } catch {
      throw error
    }

    original.headers.Authorization = `Bearer ${accessToken}`
    return api(original)
  },
)

export default api
