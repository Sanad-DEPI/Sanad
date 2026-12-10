import { render, screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { AxiosError } from 'axios'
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
      id: 'f1', headFullName: 'Sara', phoneNumber: '01000000000', address: 'Cairo', governorate: 'Cairo', isActive: true, members: [],
    })
    renderPage(auth(refresh))
    await userEvent.type(screen.getByLabelText('Head of family: full name'), 'Sara Ali')
    await userEvent.type(screen.getByLabelText('Phone number'), '01000000000')
    await userEvent.type(screen.getByLabelText('Address'), 'Cairo')
    await userEvent.type(screen.getByLabelText('Governorate'), 'Cairo')
    await userEvent.click(screen.getByRole('button', { name: 'Add a member' }))
    const member = within(screen.getByRole('group', { name: 'Member 1' }))
    await userEvent.type(member.getByLabelText('Full name'), 'Sara Ali')
    await userEvent.type(member.getByLabelText('National ID number'), '29001010101010')
    await userEvent.selectOptions(member.getByLabelText('Gender'), 'Female')
    await userEvent.type(member.getByLabelText('Date of birth'), '1990-01-01')
    await userEvent.click(member.getByRole('radio', { name: 'Set as head of family' }))
    await userEvent.click(screen.getByRole('button', { name: 'Save and continue' }))
    expect(await screen.findByText('cases page')).toBeInTheDocument()
    expect(create).toHaveBeenCalledTimes(1)
    expect(create).toHaveBeenCalledWith(
      { headFullName: 'Sara Ali', phoneNumber: '01000000000', address: 'Cairo', governorate: 'Cairo' },
      [{
        fullName: 'Sara Ali',
        nationalId: '29001010101010',
        relationship: '',
        dateOfBirth: '1990-01-01',
        gender: 'Female',
        isProvider: false,
        isHouseholdHead: true,
      }],
    )
    expect(refresh).toHaveBeenCalledTimes(1)
  }, 15_000)

  it('shows backend member validation details instead of the generic response', async () => {
    const error = new AxiosError('Request failed')
    error.response = {
      status: 400,
      data: { succeeded: false, message: 'Validation failed.', errors: { 'Members[0].NationalId': ['A valid national ID is required.'] } },
      headers: {},
    } as never
    vi.spyOn(service, 'createFamily').mockRejectedValue(error)
    renderPage(auth())
    await userEvent.type(screen.getByLabelText('Head of family: full name'), 'Sara Ali')
    await userEvent.type(screen.getByLabelText('Phone number'), '01000000000')
    await userEvent.type(screen.getByLabelText('Address'), 'Cairo')
    await userEvent.type(screen.getByLabelText('Governorate'), 'Cairo')
    await userEvent.click(screen.getByRole('button', { name: 'Add a member' }))
    const member = within(screen.getByRole('group', { name: 'Member 1' }))
    await userEvent.type(member.getByLabelText('Full name'), 'Sara Ali')
    await userEvent.type(member.getByLabelText('National ID number'), '00000000000000')
    await userEvent.selectOptions(member.getByLabelText('Gender'), 'Female')
    await userEvent.type(member.getByLabelText('Date of birth'), '1990-01-01')
    await userEvent.click(member.getByRole('radio', { name: 'Set as head of family' }))
    await userEvent.click(screen.getByRole('button', { name: 'Save and continue' }))

    expect(await screen.findByText('A valid national ID is required.')).toBeInTheDocument()
    expect(screen.getByText('Check the highlighted fields.')).toBeInTheDocument()
    expect(member.getByLabelText('National ID number')).toHaveAttribute('aria-invalid', 'true')
  }, 15_000)

  it('adds and removes member rows', async () => {
    renderPage(auth())
    await userEvent.click(screen.getByRole('button', { name: 'Add a member' }))
    expect(screen.getByText('Member 1')).toBeInTheDocument()
    await userEvent.click(screen.getByRole('button', { name: 'Remove member' }))
    expect(screen.queryByText('Member 1')).not.toBeInTheDocument()
  })
})
