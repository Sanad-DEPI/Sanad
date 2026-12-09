import { render, screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter, Route, Routes } from 'react-router-dom'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { setLanguage } from '../../app/i18n/languageStore'
import { LanguageProvider } from '../../i18n/LanguageProvider'
import { AuthContext, type AuthContextValue } from './authContext'
import { LoginPage } from './LoginPage'

function context(overrides: Partial<AuthContextValue> = {}): AuthContextValue {
  return {
    status: 'anonymous',
    user: null,
    isAuthenticated: false,
    onboardingComplete: null,
    login: vi.fn(),
    logout: vi.fn(),
    refreshAfterOnboarding: vi.fn(),
    hasRole: () => false,
    ...overrides,
  }
}

function renderLogin(value: AuthContextValue) {
  return render(
    <MemoryRouter initialEntries={['/login']}>
      <LanguageProvider>
        <AuthContext.Provider value={value}>
          <Routes>
            <Route path="/login" element={<LoginPage />} />
            <Route path="/dashboard" element={<p>donor dashboard</p>} />
            <Route path="/onboarding/family" element={<p>onboarding</p>} />
          </Routes>
        </AuthContext.Provider>
      </LanguageProvider>
    </MemoryRouter>,
  )
}

describe('LoginPage', () => {
  beforeEach(() => {
    window.localStorage.clear()
    setLanguage('en')
  })

  it('validates required fields before calling the API', async () => {
    const value = context()
    renderLogin(value)
    await userEvent.click(screen.getByRole('button', { name: 'Sign in' }))
    expect(screen.getByText('Enter your email.')).toBeInTheDocument()
    expect(screen.getByText('Enter your password.')).toBeInTheDocument()
    expect(value.login).not.toHaveBeenCalled()
  })

  it('shows the backend error for invalid credentials', async () => {
    const error = Object.assign(new Error('Invalid email or password.'), { isApiError: true, status: 401, messages: [], fieldErrors: {}, retryAfterSeconds: null })
    const value = context({ login: vi.fn().mockRejectedValue(error) })
    renderLogin(value)
    await userEvent.type(screen.getByLabelText('Email'), 'a@b.co')
    await userEvent.type(screen.getByLabelText('Password'), 'secret')
    await userEvent.click(screen.getByRole('button', { name: 'Sign in' }))
    expect(await screen.findByRole('alert')).toHaveTextContent('Invalid email or password.')
  })

  it('sends a signed-in donor to the dashboard', async () => {
    renderLogin(context({ status: 'authenticated', isAuthenticated: true, user: { email: 'a@b.co', roles: ['Donor'], expiresAtUtc: '' } }))
    await waitFor(() => expect(screen.getByText('donor dashboard')).toBeInTheDocument())
  })

  it('sends a signed-in beneficiary without a family to onboarding', async () => {
    renderLogin(context({ status: 'authenticated', isAuthenticated: true, onboardingComplete: false, user: { email: 'a@b.co', roles: ['Beneficiary'], expiresAtUtc: '' } }))
    await waitFor(() => expect(screen.getByText('onboarding')).toBeInTheDocument())
  })
})
