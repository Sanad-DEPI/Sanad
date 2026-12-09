import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter } from 'react-router-dom'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { setLanguage } from '../../app/i18n/languageStore'
import { LanguageProvider } from '../../i18n/LanguageProvider'
import * as allocation from '../../services/allocationService'
import { TreasurerPurchasesPage } from './TreasurerPurchasesPage'

const purchaseId = '9b2f64a1-5717-4562-b3fc-2c963f66afa6'

const renderAt = (path = '/treasurer/purchases') =>
  render(
    <MemoryRouter initialEntries={[path]}>
      <LanguageProvider>
        <TreasurerPurchasesPage />
      </LanguageProvider>
    </MemoryRouter>,
  )

beforeEach(() => {
  vi.restoreAllMocks()
  setLanguage('en')
})

describe('TreasurerPurchasesPage', () => {
  it('says plainly that purchases cannot be listed', () => {
    renderAt()
    expect(screen.getByText(/no list of purchase requests/)).toBeInTheDocument()
  })

  it('validates the id and the reference before confirmation', async () => {
    const complete = vi.spyOn(allocation, 'completeNeedPurchase')
    renderAt()
    await userEvent.type(screen.getByLabelText('Purchase ID'), 'nope')
    await userEvent.click(screen.getByRole('button', { name: 'Review' }))
    expect(screen.getByText('Enter a valid purchase ID (a GUID).')).toBeInTheDocument()
    expect(screen.getByText('Enter the purchase reference.')).toBeInTheDocument()
    expect(complete).not.toHaveBeenCalled()
  })

  it('completes once after confirmation, shows the returned purchase, and blocks a repeat', async () => {
    const complete = vi.spyOn(allocation, 'completeNeedPurchase').mockResolvedValue({ status: 'Completed', amount: 300 })
    renderAt()
    await userEvent.type(screen.getByLabelText('Purchase ID'), purchaseId)
    await userEvent.type(screen.getByLabelText('Purchase reference'), 'INV-9')
    await userEvent.click(screen.getByRole('button', { name: 'Review' }))
    expect(complete).not.toHaveBeenCalled()
    await userEvent.click(screen.getByRole('button', { name: 'Complete purchase' }))
    expect(complete).toHaveBeenCalledTimes(1)
    expect(complete).toHaveBeenCalledWith(purchaseId, 'INV-9')
    expect(await screen.findByText('Completed')).toBeInTheDocument()
    expect(screen.getByText('300 EGP')).toBeInTheDocument()

    await userEvent.type(screen.getByLabelText('Purchase ID'), purchaseId)
    await userEvent.type(screen.getByLabelText('Purchase reference'), 'INV-9')
    await userEvent.click(screen.getByRole('button', { name: 'Review' }))
    expect(screen.getByText('This purchase was already completed in this session.')).toBeInTheDocument()
    expect(complete).toHaveBeenCalledTimes(1)
  })

  it('shows the server message when completion is refused', async () => {
    vi.spyOn(allocation, 'completeNeedPurchase').mockRejectedValue(new Error('Purchase is already completed.'))
    renderAt()
    await userEvent.type(screen.getByLabelText('Purchase ID'), purchaseId)
    await userEvent.type(screen.getByLabelText('Purchase reference'), 'INV-9')
    await userEvent.click(screen.getByRole('button', { name: 'Review' }))
    await userEvent.click(screen.getByRole('button', { name: 'Complete purchase' }))
    expect(await screen.findByText('Purchase is already completed.')).toBeInTheDocument()
  })

  it('pre-fills the purchase id from the link', () => {
    renderAt(`/treasurer/purchases?purchaseId=${purchaseId}`)
    expect(screen.getByLabelText('Purchase ID')).toHaveValue(purchaseId)
  })
})
