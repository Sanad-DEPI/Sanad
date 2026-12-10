import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter, Route, Routes } from 'react-router-dom'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { setLanguage } from '../../app/i18n/languageStore'
import { simulatePayment } from '../../services/donationService'
import { LanguageProvider } from '../../i18n/LanguageProvider'
import { FakePaymentPage } from './FakePaymentPage'

vi.mock('../../services/donationService', () => ({
  simulatePayment: vi.fn(),
}))

describe('FakePaymentPage', () => {
  beforeEach(() => {
    window.localStorage.clear()
    window.sessionStorage.clear()
    setLanguage('ar')
    vi.mocked(simulatePayment).mockReset()
  })

  function renderPage() {
    return render(
      <MemoryRouter initialEntries={['/payments/fake/test-ref']}>
        <LanguageProvider>
          <Routes>
            <Route path="/payments/fake/:gatewayRef" element={<FakePaymentPage />} />
            <Route path="/payments/return" element={<h1>نتيجة الدفع</h1>} />
          </Routes>
        </LanguageProvider>
      </MemoryRouter>,
    )
  }

  it('simulates successful payment and returns to the payment result page', async () => {
    vi.mocked(simulatePayment).mockResolvedValue()
    const user = userEvent.setup()
    renderPage()

    await user.click(await screen.findByRole('button', { name: 'نجاح الدفع' }))

    expect(simulatePayment).toHaveBeenCalledWith('test-ref', true, undefined)
    expect(await screen.findByRole('heading', { name: 'نتيجة الدفع' })).toBeInTheDocument()
  })

  it('simulates failed payment and returns to the payment result page', async () => {
    vi.mocked(simulatePayment).mockResolvedValue()
    const user = userEvent.setup()
    renderPage()

    await user.click(await screen.findByRole('button', { name: 'فشل الدفع' }))

    expect(simulatePayment).toHaveBeenCalledWith('test-ref', false, undefined)
    expect(await screen.findByRole('heading', { name: 'نتيجة الدفع' })).toBeInTheDocument()
  })

  it('uses the matching guest receipt token without putting it in the URL', async () => {
    window.sessionStorage.setItem('sanad.pendingDonation', JSON.stringify({
      kind: 'guest',
      donationId: 'donation-1',
      receiptToken: 'guest-token',
      gatewayRef: 'test-ref',
    }))
    vi.mocked(simulatePayment).mockResolvedValue()
    const user = userEvent.setup()
    renderPage()

    await user.click(await screen.findByRole('button', { name: 'نجاح الدفع' }))

    expect(simulatePayment).toHaveBeenCalledWith('test-ref', true, 'guest-token')
  })
})
