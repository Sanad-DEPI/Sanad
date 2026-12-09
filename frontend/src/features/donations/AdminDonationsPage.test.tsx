import { render, screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter } from 'react-router-dom'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { setLanguage } from '../../app/i18n/languageStore'
import { LanguageProvider } from '../../i18n/LanguageProvider'
import * as donationService from '../../services/donationService'
import type { Donation } from '../../types/donations'
import type { AppRole } from '../../types/roles'
import { AuthContext, type AuthContextValue } from '../auth/authContext'
import { AdminDonationsPage } from './AdminDonationsPage'

const d = (over: Partial<Donation>): Donation => ({
  id: 'don-1', amount: 250, fee: null, currency: null, status: 'Succeeded', categoryName: 'Food',
  createdAtUtc: '2026-03-10T08:00:00Z', expiresAtUtc: null, receiptNumber: 'R-1', ...over,
})

function auth(role: AppRole): AuthContextValue {
  return {
    status: 'authenticated', user: { email: 'a@b.c', roles: [role], expiresAtUtc: '' }, isAuthenticated: true,
    onboardingComplete: null, login: async () => { throw new Error('unused') }, logout: async () => {},
    refreshAfterOnboarding: async () => {}, hasRole: (r) => r === role,
  }
}

const renderAs = (role: AppRole) =>
  render(
    <AuthContext.Provider value={auth(role)}>
      <MemoryRouter>
        <LanguageProvider>
          <AdminDonationsPage />
        </LanguageProvider>
      </MemoryRouter>
    </AuthContext.Provider>,
  )

const rows = [
  d({ id: 'a', receiptNumber: 'R-A', status: 'Succeeded', categoryName: 'Food' }),
  d({ id: 'b', receiptNumber: 'R-B', status: 'RefundRequested', categoryName: 'Health', createdAtUtc: '2026-03-12T08:00:00Z' }),
  d({ id: 'c', receiptNumber: 'R-C', status: 'Refunded', categoryName: 'Health' }),
]

beforeEach(() => {
  vi.restoreAllMocks()
  setLanguage('en')
  vi.spyOn(donationService, 'listAllDonations').mockResolvedValue(rows)
})

const rowOf = (name: string) => screen.getByText(name).closest('tr') as HTMLElement

describe('AdminDonationsPage', () => {
  it('shows the Manager the start-refund action on a succeeded donation only', async () => {
    renderAs('Manager')
    await screen.findByText('R-A')
    expect(within(rowOf('R-A')).getByRole('button', { name: 'Start refund' })).toBeInTheDocument()
    expect(within(rowOf('R-B')).queryByRole('button', { name: 'Start refund' })).not.toBeInTheDocument()
    expect(within(rowOf('R-C')).queryByRole('button')).not.toBeInTheDocument()
  })

  it('never shows the Treasurer the start-refund action, but lets them resolve an open refund', async () => {
    renderAs('Treasurer')
    await screen.findByText('R-A')
    expect(screen.queryByRole('button', { name: 'Start refund' })).not.toBeInTheDocument()
    expect(within(rowOf('R-B')).getByRole('button', { name: 'Confirm refunded' })).toBeInTheDocument()
  })

  it('starts a refund once, after confirmation', async () => {
    const start = vi.spyOn(donationService, 'startRefund').mockResolvedValue(d({ status: 'RefundRequested' }))
    renderAs('Manager')
    await userEvent.click(within(await screen.findByText('R-A').then(() => rowOf('R-A'))).getByRole('button', { name: 'Start refund' }))
    expect(start).not.toHaveBeenCalled()
    await userEvent.click(screen.getByRole('button', { name: 'Yes, start the refund' }))
    expect(start).toHaveBeenCalledTimes(1)
    expect(start).toHaveBeenCalledWith('a')
    expect(await screen.findByText('The refund was started.')).toBeInTheDocument()
  })

  it('requires a reason to resolve, and sends confirmedRefunded true', async () => {
    const resolve = vi.spyOn(donationService, 'resolveRefund').mockResolvedValue(d({ status: 'Refunded' }))
    renderAs('Treasurer')
    await screen.findByText('R-B')
    await userEvent.click(within(rowOf('R-B')).getByRole('button', { name: 'Confirm refunded' }))
    await userEvent.click(screen.getByRole('button', { name: 'Confirm refund' }))
    expect(screen.getByText('Write a comment first.')).toBeInTheDocument()
    expect(resolve).not.toHaveBeenCalled()
    await userEvent.type(screen.getByLabelText('Reason'), 'Bank confirmed the return')
    await userEvent.click(screen.getByRole('button', { name: 'Confirm refund' }))
    expect(resolve).toHaveBeenCalledTimes(1)
    expect(resolve).toHaveBeenCalledWith('b', true, 'Bank confirmed the return')
  })

  it('sends confirmedRefunded false when the refund did not happen', async () => {
    const resolve = vi.spyOn(donationService, 'resolveRefund').mockResolvedValue(d({ status: 'Succeeded' }))
    renderAs('Manager')
    await screen.findByText('R-B')
    await userEvent.click(within(rowOf('R-B')).getByRole('button', { name: 'Not refunded' }))
    await userEvent.type(screen.getByLabelText('Reason'), 'Gateway declined')
    await userEvent.click(screen.getByRole('button', { name: 'Record not refunded' }))
    expect(resolve).toHaveBeenCalledWith('b', false, 'Gateway declined')
  })

  it('shows the server message when the refund is refused', async () => {
    vi.spyOn(donationService, 'startRefund').mockRejectedValue(new Error('Payment gateway unavailable.'))
    renderAs('Manager')
    await screen.findByText('R-A')
    await userEvent.click(within(rowOf('R-A')).getByRole('button', { name: 'Start refund' }))
    await userEvent.click(screen.getByRole('button', { name: 'Yes, start the refund' }))
    expect(await screen.findByText('Payment gateway unavailable.')).toBeInTheDocument()
  })

  it('filters the loaded page by status and category, and clears the filters', async () => {
    renderAs('Manager')
    await screen.findByText('R-A')
    await userEvent.selectOptions(screen.getByLabelText('Status'), 'Refunded')
    expect(screen.queryByText('R-A')).not.toBeInTheDocument()
    expect(screen.getByText('R-C')).toBeInTheDocument()
    await userEvent.selectOptions(screen.getByLabelText('Donation category'), 'Food')
    expect(screen.getByText('No donation on this page matches these filters.')).toBeInTheDocument()
    await userEvent.click(screen.getByRole('button', { name: 'Clear filters' }))
    expect(screen.getByText('R-A')).toBeInTheDocument()
  })

  it('shows an empty state', async () => {
    vi.spyOn(donationService, 'listAllDonations').mockResolvedValue([])
    renderAs('Manager')
    expect(await screen.findByText('There are no donations to show.')).toBeInTheDocument()
  })
})
