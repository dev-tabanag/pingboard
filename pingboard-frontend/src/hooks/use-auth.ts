import { createContext, useContext } from 'react'
import type { AuthResponse, User } from '@/types/auth'

export type AuthContextValue = {
  user: User | null
  // Message to show on the login page after signOut(notice), e.g. "Password updated."
  notice: string | null
  // Stores a successful login/register response and marks the user as signed in.
  signIn: (auth: AuthResponse) => void
  // Replaces the signed-in user's details (for example after editing the profile).
  updateUser: (user: User) => void
  signOut: (notice?: string) => void
}

export const AuthContext = createContext<AuthContextValue | null>(null)

export function useAuth() {
  const context = useContext(AuthContext)
  if (!context) throw new Error('useAuth must be used inside <AuthProvider>')
  return context
}
