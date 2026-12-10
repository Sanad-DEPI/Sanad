import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter } from 'react-router-dom'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { setLanguage } from '../../app/i18n/languageStore'
import { AuthProvider } from '../auth/AuthProvider'
import { LanguageProvider } from '../../i18n/LanguageProvider'
import * as donationService from '../../services/donationService'
import { GuestDonatePage } from './GuestDonatePage'

function renderPage(path = '/donate/guest') {
  return render(
    <MemoryRouter initialEntries={[path]}>
      <LanguageProvider>
        <AuthProvider>
          <GuestDonatePage />
        </AuthProvider>
      </LanguageProvider>
    </MemoryRouter>,
  )
}

describe('GuestDonatePage', () => {
  beforeEach(() => {
    window.localStorage.clear()
    window.sessionStorage.clear()
    setLanguage('en')
  })

  it('validates amount and email before calling the API', async () => {
    const spy = vi.spyOn(donationService, 'createGuestDonation')
    renderPage()
    await userEvent.click(screen.getByRole('button', { name: 'Continue to payment' }))
    expect(screen.getByText('Enter a valid amount greater than zero.')).toBeInTheDocument()
    expect(screen.getByText('Enter an email address for your receipt.')).toBeInTheDocument()
    expect(spy).not.toHaveBeenCalled()
  })

  it('stores the donation id and receipt token in session storage before opening the gateway', async () => {
    vi.spyOn(donationService, 'createGuestDonation').mockResolvedValue({
      donationId: 'd1', receiptToken: 'tok', paymentUrl: 'http://localhost:5174/payments/fake/fake-123', amount: 100, fee: 3, currency: 'EGP', expiresAtUtc: null,
    })
    renderPage('/donate/guest?amount=100')
    await userEvent.type(screen.getByLabelText('Email for your receipt'), 'a@b.co')
    await userEvent.click(screen.getByRole('button', { name: 'Continue to payment' }))
    await vi.waitFor(() => expect(window.sessionStorage.getItem('sanad.pendingDonation')).not.toBeNull())
    expect(JSON.parse(window.sessionStorage.getItem('sanad.pendingDonation')!)).toMatchObject({
      donationId: 'd1',
      receiptToken: 'tok',
      gatewayRef: 'fake-123',
      amount: 100,
      fee: 3,
    })
    // The donation summary page is gone: the donor goes straight to the gateway.
    expect(screen.queryByText('Donation summary')).not.toBeInTheDocument()
  })
})
