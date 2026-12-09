import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter, Route, Routes } from 'react-router-dom'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { setLanguage } from '../../app/i18n/languageStore'
import { LanguageProvider } from '../../i18n/LanguageProvider'
import * as service from '../../services/beneficiaryService'
import { AuthContext, type AuthContextValue } from '../auth/authContext'
import { FamilyOnboardingPage } from './FamilyOnboardingPage'

function auth(refresh = vi.fn(async () => {})): AuthContextValue {
  return {
    status: 'authenticated',
    user: { email: 'b@x.co', roles: ['Beneficiary'], expiresAtUtc: '' },
    isAuthenticated: true,
    onboardingComplete: false,
    login: async () => {
      throw new Error('unused')
    },
    logout: async () => {},
    refreshAfterOnboarding: refresh,
    hasRole: (role) => role === 'Beneficiary',
  }
}

function renderPage(value: AuthContextValue) {
  return render(
    <AuthContext.Provider value={value}>
      <MemoryRouter initialEntries={['/onboarding/family']}>
        <LanguageProvider>
          <Routes>
            <Route path="onboarding/family" element={<FamilyOnboardingPage />} />
            <Route path="beneficiary/cases" element={<p>cases page</p>} />
          </Routes>
        </LanguageProvider>
      </MemoryRouter>
    </AuthContext.Provider>,
  )
}

describe('FamilyOnboardingPage', () => {
  beforeEach(() => setLanguage('en'))

  it('does not call the API while required fields are empty', async () => {
    const spy = vi.spyOn(service, 'createFamily')
    renderPage(auth())
    await userEvent.click(screen.getByRole('button', { name: 'Save and continue' }))
    expect(screen.getAllByText('This field is required.').length).toBeGreaterThan(0)
    expect(spy).not.toHaveBeenCalled()
  })

  it('creates the family, renews the session, then opens the cases page', async () => {
    const refresh = vi.fn(async () => {})
    const create = vi.spyOn(service, 'createFamily').mockResolvedValue({
      id: 'f1', headFullName: 'Sara', nationalId: null, phoneNumber: null, address: null, isActive: true, members: [],
    })
    renderPage(auth(refresh))
    await userEvent.type(screen.getByLabelText('Head of family: full name'), 'Sara Ali')
    await userEvent.type(screen.getByLabelText('National ID number'), '29001010101010')
    await userEvent.type(screen.getByLabelText('Phone number'), '01000000000')
    await userEvent.type(screen.getByLabelText('Address'), 'Cairo')
    await userEvent.click(screen.getByRole('button', { name: 'Save and continue' }))
    expect(await screen.findByText('cases page')).toBeInTheDocument()
    expect(create).toHaveBeenCalledTimes(1)
    expect(refresh).toHaveBeenCalledTimes(1)
  })

  it('adds and removes member rows', async () => {
    renderPage(auth())
    await userEvent.click(screen.getByRole('button', { name: 'Add a member' }))
    expect(screen.getByText('Member 1')).toBeInTheDocument()
    await userEvent.click(screen.getByRole('button', { name: 'Remove member' }))
    expect(screen.queryByText('Member 1')).not.toBeInTheDocument()
  })
})
