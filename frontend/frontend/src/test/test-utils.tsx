import { render } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import App from '../app/App'
import { LanguageProvider } from '../app/i18n/LanguageProvider'
import { AuthProvider } from '../features/auth/AuthProvider'
import { AuthContext, type AuthContextValue } from '../features/auth/authContext'
import type { AuthenticatedUser } from '../types/auth'

export function renderApp(initialEntries: string[] = ['/'], user?: AuthenticatedUser) {
  const app = (
    <LanguageProvider>
      <MemoryRouter initialEntries={initialEntries}>
        <App />
      </MemoryRouter>
    </LanguageProvider>
  )
  if (!user) {
    return render(<AuthProvider>{app}</AuthProvider>)
  }

  const authValue: AuthContextValue = {
    user,
    isAuthenticated: true,
    login: async () => {},
    logout: () => {},
    markOnboardingComplete: () => {},
    hasRole: (role) => user.roles.includes(role),
  }

  return render(<AuthContext.Provider value={authValue}>{app}</AuthContext.Provider>)
}

export function axiosResponse<T>(data: T) {
  return {
    data,
    status: 200,
    statusText: 'OK',
    headers: {},
    config: { headers: {} },
  } as never
}
