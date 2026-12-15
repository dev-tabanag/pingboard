import type { AuthResponse } from '@/types/auth'

const STORAGE_KEY = 'pingboard.session'
const SIGNED_OUT_EVENT = 'pingboard:signed-out'

export function readSession(): AuthResponse | null {
  const raw = localStorage.getItem(STORAGE_KEY)
  if (!raw) return null

  try {
    return JSON.parse(raw) as AuthResponse
  } catch {
    localStorage.removeItem(STORAGE_KEY)
    return null
  }
}

export function saveSession(session: AuthResponse) {
  localStorage.setItem(STORAGE_KEY, JSON.stringify(session))
}

export function clearSession() {
  localStorage.removeItem(STORAGE_KEY)
}

// Lets the auth provider know when the API layer had to drop the session
// (for example when the refresh token was rejected).
export function notifySignedOut() {
  window.dispatchEvent(new Event(SIGNED_OUT_EVENT))
}

export function onSignedOut(listener: () => void) {
  window.addEventListener(SIGNED_OUT_EVENT, listener)
  return () => window.removeEventListener(SIGNED_OUT_EVENT, listener)
}
