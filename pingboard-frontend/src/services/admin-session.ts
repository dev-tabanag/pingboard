// The admin token lives only in this tab (sessionStorage) and only for a few minutes. It is separate from the
// normal session: the admin API accepts nothing else.
const STORAGE_KEY = 'pingboard.admin-session'
const EXPIRED_EVENT = 'pingboard:admin-expired'

type AdminSession = { accessToken: string; expiresAt: string }

export function readAdminSession(): AdminSession | null {
  const raw = sessionStorage.getItem(STORAGE_KEY)
  if (!raw) return null

  try {
    const session = JSON.parse(raw) as AdminSession
    if (new Date(session.expiresAt).getTime() <= Date.now()) {
      sessionStorage.removeItem(STORAGE_KEY)
      return null
    }
    return session
  } catch {
    sessionStorage.removeItem(STORAGE_KEY)
    return null
  }
}

export function saveAdminSession(session: AdminSession) {
  sessionStorage.setItem(STORAGE_KEY, JSON.stringify(session))
}

export function clearAdminSession() {
  sessionStorage.removeItem(STORAGE_KEY)
}

// Tells the admin gate to ask for a new code (the admin token ran out or was refused).
export function notifyAdminExpired() {
  window.dispatchEvent(new Event(EXPIRED_EVENT))
}

export function onAdminExpired(listener: () => void) {
  window.addEventListener(EXPIRED_EVENT, listener)
  return () => window.removeEventListener(EXPIRED_EVENT, listener)
}
