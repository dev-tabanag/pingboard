import { useCallback, useEffect, useMemo, useState, type ReactNode } from 'react'
import { AuthContext, type AuthContextValue } from '@/hooks/use-auth'
import { logout } from '@/services/auth'
import { clearSession, onSignedOut, readSession, saveSession } from '@/services/session'
import type { User } from '@/types/auth'

export function AuthProvider({ children }: { children: ReactNode }) {
  const [user, setUser] = useState<User | null>(() => readSession()?.user ?? null)
  const [notice, setNotice] = useState<string | null>(null)

  // The API layer drops the session if the refresh token is rejected.
  useEffect(() => onSignedOut(() => setUser(null)), [])

  const signIn = useCallback<AuthContextValue['signIn']>((auth) => {
    saveSession(auth)
    setNotice(null)
    setUser(auth.user)
  }, [])

  const updateUser = useCallback<AuthContextValue['updateUser']>((updated) => {
    const session = readSession()
    if (session) saveSession({ ...session, user: updated })
    setUser(updated)
  }, [])

  const signOut = useCallback<AuthContextValue['signOut']>((message) => {
    const session = readSession()
    clearSession()
    setNotice(message ?? null)
    setUser(null)
    // Revoke the refresh token on the server; the user is signed out locally either way.
    if (session) void logout(session.refreshToken).catch(() => {})
  }, [])

  const value = useMemo(
    () => ({ user, notice, signIn, updateUser, signOut }),
    [user, notice, signIn, updateUser, signOut],
  )

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>
}
