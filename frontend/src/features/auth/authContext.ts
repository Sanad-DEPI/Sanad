import { createContext, useContext } from 'react'
import type { SessionUser } from '../../types/auth'

export type AuthStatus = 'loading' | 'anonymous' | 'authenticated'

export interface AuthContextValue {
  status: AuthStatus
  user: SessionUser | null
  isAuthenticated: boolean
  /** Beneficiary only: null while unknown, false until a family exists. */
  onboardingComplete: boolean | null
  login: (email: string, password: string) => Promise<SessionUser>
  logout: () => Promise<void>
  /** Call after POST /families: renews the token pair and re-checks onboarding. */
  refreshAfterOnboarding: () => Promise<void>
  hasRole: (role: string) => boolean
}

export const AuthContext = createContext<AuthContextValue | null>(null)

export function useAuth(): AuthContextValue {
  const value = useContext(AuthContext)
  if (!value) throw new Error('useAuth must be used within an AuthProvider')
  return value
}
