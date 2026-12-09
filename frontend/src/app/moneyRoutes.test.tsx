import { render, screen } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { AuthContext, type AuthContextValue } from '../features/auth/authContext'
import { LanguageProvider } from '../i18n/LanguageProvider'
import { setLanguage } from './i18n/languageStore'
import * as donationService from '../services/donationService'
import * as payoutService from '../services/payoutService'
import type { AppRole } from '../types/roles'
import App from './App'

function auth(role: AppRole): AuthContextValue {
  return {
    status: 'authenticated', user: { email: 'a@b.c', roles: [role], expiresAtUtc: '' }, isAuthenticated: true,
    onboardingComplete: null, login: async () => { throw new Error('unused') }, logout: async () => {},
    refreshAfterOnboarding: async () => {}, hasRole: (r) => r === role,
  }
}

function renderAt(path: string, role: AppRole) {
  return render(
    <AuthContext.Provider value={auth(role)}>
      <MemoryRouter initialEntries={[path]}>
        <LanguageProvider>
          <App />
        </LanguageProvider>
      </MemoryRouter>
    </AuthContext.Provider>,
  )
}

describe('payout, donation and purchase routes', () => {
  beforeEach(() => {
    vi.restoreAllMocks()
    setLanguage('en')
    vi.spyOn(payoutService, 'listPayouts').mockResolvedValue([])
    vi.spyOn(donationService, 'listAllDonations').mockResolvedValue([])
  })

  it.each([
    ['/payouts', 'Manager'],
    ['/payouts', 'PayoutAuditor'],
    ['/payouts', 'Treasurer'],
    ['/payouts/new', 'Manager'],
    ['/donations', 'Manager'],
    ['/donations', 'Treasurer'],
    ['/treasurer/purchases', 'Treasurer'],
  ] as [string, AppRole][])('lets %s through for %s', async (path, role) => {
    renderAt(path, role)
    expect(await screen.findByRole('heading', { level: 1 })).toBeInTheDocument()
    expect(screen.queryByText('You do not have access')).not.toBeInTheDocument()
  })

  it.each([
    ['/payouts', 'Donor'],
    ['/payouts', 'Auditor'],
    ['/payouts/new', 'Treasurer'],
    ['/payouts/new', 'PayoutAuditor'],
    ['/donations', 'PayoutAuditor'],
    ['/donations', 'Donor'],
    ['/treasurer/purchases', 'Manager'],
    ['/treasurer/purchases', 'PayoutAuditor'],
  ] as [string, AppRole][])('sends %s to access denied for %s', async (path, role) => {
    renderAt(path, role)
    expect(await screen.findByRole('heading', { level: 1, name: 'You do not have access' })).toBeInTheDocument()
  })
})
