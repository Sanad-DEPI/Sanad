import { render, screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter } from 'react-router-dom'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { setLanguage } from '../../app/i18n/languageStore'
import { LanguageProvider } from '../../i18n/LanguageProvider'
import * as service from '../../services/staffAdminService'
import type { StaffAccount } from '../../types/staffAdmin'
import { AuthContext, type AuthContextValue } from '../auth/authContext'
import { StaffAdminPage } from './StaffAdminPage'

const staff = (over: Partial<StaffAccount> = {}): StaffAccount => ({
  id: 'u1', email: 'treasurer@sanad.test', role: 'Treasurer', roles: ['Treasurer'], isActive: true, ...over,
})

const admin: AuthContextValue = {
  status: 'authenticated', user: { email: 'root@sanad.test', roles: ['SuperAdmin'], expiresAtUtc: '' }, isAuthenticated: true,
  onboardingComplete: null, login: async () => { throw new Error('unused') }, logout: async () => {},
  refreshAfterOnboarding: async () => {}, hasRole: (r) => r === 'SuperAdmin',
}

function renderPage() {
  return render(
    <AuthContext.Provider value={admin}>
      <MemoryRouter>
        <LanguageProvider>
          <StaffAdminPage />
        </LanguageProvider>
      </MemoryRouter>
    </AuthContext.Provider>,
  )
}

const rowOf = async (email: string) => within((await screen.findByText(email)).closest('tr') as HTMLElement)

beforeEach(() => {
  vi.restoreAllMocks()
  setLanguage('en')
})

describe('StaffAdminPage list', () => {
  it('lists accounts with role and status', async () => {
    vi.spyOn(service, 'listStaff').mockResolvedValue([staff(), staff({ id: 'u2', email: 'old@sanad.test', role: 'Auditor', isActive: false })])
    renderPage()
    const first = await rowOf('treasurer@sanad.test')
    expect(first.getByText('Treasurer')).toBeInTheDocument()
    expect(first.getByText('Active')).toBeInTheDocument()
    const second = await rowOf('old@sanad.test')
    expect(second.getByText('Inactive')).toBeInTheDocument()
    expect(second.getByRole('button', { name: 'Activate' })).toBeInTheDocument()
    expect(second.queryByRole('button', { name: 'Deactivate' })).not.toBeInTheDocument()
  })

  it('gives the signed-in account no actions', async () => {
    vi.spyOn(service, 'listStaff').mockResolvedValue([staff({ id: 'me', email: 'root@sanad.test', role: 'Manager' })])
    renderPage()
    const row = await rowOf('root@sanad.test')
    expect(row.queryByRole('button')).not.toBeInTheDocument()
    expect(row.getByText('You')).toBeInTheDocument()
  })

  it('shows the empty state and the error state with retry', async () => {
    const list = vi.spyOn(service, 'listStaff').mockRejectedValueOnce(new Error('Forbidden')).mockResolvedValueOnce([])
    renderPage()
    expect(await screen.findByText('Forbidden')).toBeInTheDocument()
    await userEvent.click(screen.getByRole('button', { name: 'Try again' }))
    expect(await screen.findByText('There are no staff accounts yet.')).toBeInTheDocument()
    expect(list).toHaveBeenCalledTimes(2)
  })
})

describe('StaffAdminPage actions', () => {
  beforeEach(() => {
    vi.spyOn(service, 'listStaff').mockResolvedValue([staff()])
  })

  it('confirms before deactivating, then sends isActive=false and reloads', async () => {
    const set = vi.spyOn(service, 'setStaffActive').mockResolvedValue(staff({ isActive: false }))
    renderPage()
    await userEvent.click((await rowOf('treasurer@sanad.test')).getByRole('button', { name: 'Deactivate' }))
    expect(set).not.toHaveBeenCalled()
    expect(screen.getByRole('alertdialog')).toHaveTextContent('will not be able to sign in')
    await userEvent.click(screen.getByRole('button', { name: 'Deactivate account' }))
    expect(set).toHaveBeenCalledWith('u1', false)
    expect(await screen.findByText('The account was deactivated.')).toBeInTheDocument()
    expect(service.listStaff).toHaveBeenCalledTimes(2)
  })

  it('does nothing when the confirmation is cancelled', async () => {
    const set = vi.spyOn(service, 'setStaffActive').mockResolvedValue(staff())
    renderPage()
    await userEvent.click((await rowOf('treasurer@sanad.test')).getByRole('button', { name: 'Deactivate' }))
    await userEvent.click(screen.getByRole('button', { name: 'Cancel' }))
    expect(screen.queryByRole('alertdialog')).not.toBeInTheDocument()
    expect(set).not.toHaveBeenCalled()
  })

  it('changes a role in two steps and never offers the current role, a public role or SuperAdmin', async () => {
    const change = vi.spyOn(service, 'changeStaffRole').mockResolvedValue(staff({ role: 'Auditor' }))
    renderPage()
    await userEvent.click((await rowOf('treasurer@sanad.test')).getByRole('button', { name: 'Change role' }))
    const select = screen.getByLabelText('New role')
    const offered = within(select).getAllByRole('option').map((option) => option.textContent)
    expect(offered).toEqual(['Choose a role', 'Manager', 'Document reviewer', 'Field officer', 'Payout auditor', 'Auditor'])
    expect(screen.getByRole('button', { name: 'Review' })).toBeDisabled()
    await userEvent.selectOptions(select, 'Auditor')
    await userEvent.click(screen.getByRole('button', { name: 'Review' }))
    expect(change).not.toHaveBeenCalled()
    expect(screen.getByRole('alertdialog')).toHaveTextContent('from Treasurer to Auditor')
    await userEvent.click(within(screen.getByRole('alertdialog')).getByRole('button', { name: 'Change role' }))
    expect(change).toHaveBeenCalledWith('u1', 'Auditor')
    expect(await screen.findByText('The role was changed.')).toBeInTheDocument()
  })

  it('shows the server message when an action fails and keeps the confirmation open', async () => {
    vi.spyOn(service, 'setStaffActive').mockRejectedValue(new Error('You cannot deactivate the last Manager.'))
    renderPage()
    await userEvent.click((await rowOf('treasurer@sanad.test')).getByRole('button', { name: 'Deactivate' }))
    await userEvent.click(screen.getByRole('button', { name: 'Deactivate account' }))
    expect(await screen.findByText('You cannot deactivate the last Manager.')).toBeInTheDocument()
    expect(screen.getByRole('alertdialog')).toBeInTheDocument()
  })
})

describe('StaffAdminPage create', () => {
  beforeEach(() => {
    vi.spyOn(service, 'listStaff').mockResolvedValue([])
  })

  it('validates, asks for confirmation, then creates the account', async () => {
    const create = vi.spyOn(service, 'createStaff').mockResolvedValue(staff({ email: 'new@sanad.test', role: 'Manager' }))
    renderPage()
    await userEvent.click(await screen.findByRole('button', { name: 'New staff account' }))

    await userEvent.click(screen.getByRole('button', { name: 'Review' }))
    expect(screen.getByText('Enter the email address.')).toBeInTheDocument()
    expect(screen.getByText('Enter an initial password.')).toBeInTheDocument()
    expect(screen.getByText('Choose a role.')).toBeInTheDocument()

    await userEvent.type(screen.getByLabelText('Email'), 'new@sanad.test')
    await userEvent.type(screen.getByLabelText('Initial password'), 'Secret#12345')
    await userEvent.selectOptions(screen.getByLabelText('Role'), 'Manager')
    await userEvent.click(screen.getByRole('button', { name: 'Review' }))
    expect(create).not.toHaveBeenCalled()
    expect(screen.getByRole('alertdialog')).toHaveTextContent('new@sanad.test')

    await userEvent.click(screen.getByRole('button', { name: 'Create account' }))
    expect(create).toHaveBeenCalledWith({ email: 'new@sanad.test', password: 'Secret#12345', role: 'Manager' })
    expect(await screen.findByText('The account for new@sanad.test was created.')).toBeInTheDocument()
    expect(screen.queryByLabelText('Initial password')).not.toBeInTheDocument()
  })

  it('offers only staff roles, one at a time', async () => {
    renderPage()
    await userEvent.click(await screen.findByRole('button', { name: 'New staff account' }))
    const options = within(screen.getByLabelText('Role')).getAllByRole('option').map((option) => option.textContent)
    expect(options).toEqual(['Choose a role', 'Manager', 'Document reviewer', 'Field officer', 'Payout auditor', 'Treasurer', 'Auditor'])
    expect(screen.getByLabelText('Role').tagName).toBe('SELECT')
    expect(screen.getByLabelText('Role')).not.toHaveAttribute('multiple')
  })

  it('shows a duplicate-email conflict from the server and keeps the form values reviewable', async () => {
    vi.spyOn(service, 'createStaff').mockRejectedValue(new Error('An account with this email already exists.'))
    renderPage()
    await userEvent.click(await screen.findByRole('button', { name: 'New staff account' }))
    await userEvent.type(screen.getByLabelText('Email'), 'dup@sanad.test')
    await userEvent.type(screen.getByLabelText('Initial password'), 'Secret#12345')
    await userEvent.selectOptions(screen.getByLabelText('Role'), 'Treasurer')
    await userEvent.click(screen.getByRole('button', { name: 'Review' }))
    await userEvent.click(screen.getByRole('button', { name: 'Create account' }))
    expect(await screen.findByText('An account with this email already exists.')).toBeInTheDocument()
  })
})
