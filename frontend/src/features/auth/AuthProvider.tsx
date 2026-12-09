import { useCallback, useEffect, useMemo, useState, type ReactNode } from 'react'
import { SESSION_REFRESHED_EVENT, UNAUTHORIZED_EVENT, http, refreshSession } from '../../services/api'
import { login as loginRequest, logout as logoutRequest, restoreSession } from '../../services/authService'
import { isApiError } from '../../services/errors'
import { getRefreshToken } from '../../services/tokenStore'
import { allRoles } from '../../types/roles'
import type { AppRole } from '../../types/roles'
import type { LoginResponse, SessionUser } from '../../types/auth'
import { AuthContext, type AuthContextValue, type AuthStatus } from './authContext'

function toSessionUser(session: LoginResponse): SessionUser {
  return {
    email: session.email,
    roles: session.roles.filter((role): role is AppRole => (allRoles as string[]).includes(role)),
    expiresAtUtc: session.expiresAtUtc,
  }
}

// A Beneficiary without a family gets 403 (onboarding policy) or 404 from GET /families/me.
async function checkOnboarding(): Promise<boolean | null> {
  try {
    await http.get('/families/me')
    return true
  } catch (error) {
    if (isApiError(error) && (error.status === 403 || error.status === 404)) return false
    return null
  }
}

export function AuthProvider({ children }: { children: ReactNode }) {
  const [status, setStatus] = useState<AuthStatus>(() => (getRefreshToken() ? 'loading' : 'anonymous'))
  const [user, setUser] = useState<SessionUser | null>(null)
  const [onboardingComplete, setOnboardingComplete] = useState<boolean | null>(null)

  const establish = useCallback(async (session: LoginResponse) => {
    const next = toSessionUser(session)
    const isBeneficiary = next.roles.includes('Beneficiary')
    setOnboardingComplete(isBeneficiary ? await checkOnboarding() : null)
    setUser(next)
    setStatus('authenticated')
    return next
  }, [])

  const clear = useCallback(() => {
    setUser(null)
    setOnboardingComplete(null)
    setStatus('anonymous')
  }, [])

  // Restore the session on first load from the stored refresh token.
  useEffect(() => {
    if (!getRefreshToken()) return
    let cancelled = false
    void restoreSession().then(async (session) => {
      if (cancelled) return
      if (session) await establish(session)
      else clear()
    })
    return () => {
      cancelled = true
    }
  }, [establish, clear])

  useEffect(() => {
    window.addEventListener(UNAUTHORIZED_EVENT, clear)
    return () => window.removeEventListener(UNAUTHORIZED_EVENT, clear)
  }, [clear])

  // Keep the displayed expiry in step when the API client silently refreshes the token.
  useEffect(() => {
    const onRefreshed = (event: Event) => {
      const session = (event as CustomEvent<LoginResponse>).detail
      if (session) setUser(toSessionUser(session))
    }
    window.addEventListener(SESSION_REFRESHED_EVENT, onRefreshed)
    return () => window.removeEventListener(SESSION_REFRESHED_EVENT, onRefreshed)
  }, [])

  const login = useCallback(
    async (email: string, password: string) => establish(await loginRequest(email, password)),
    [establish],
  )

  const logout = useCallback(async () => {
    await logoutRequest()
    clear()
  }, [clear])

  const refreshAfterOnboarding = useCallback(async () => {
    const session = await refreshSession()
    if (session) await establish(session)
  }, [establish])

  const value = useMemo<AuthContextValue>(
    () => ({
      status,
      user,
      isAuthenticated: status === 'authenticated',
      onboardingComplete,
      login,
      logout,
      refreshAfterOnboarding,
      hasRole: (role: string) => user?.roles.includes(role as AppRole) ?? false,
    }),
    [status, user, onboardingComplete, login, logout, refreshAfterOnboarding],
  )

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>
}
