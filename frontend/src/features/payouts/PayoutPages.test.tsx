import { render, screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter, Route, Routes } from 'react-router-dom'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { setLanguage } from '../../app/i18n/languageStore'
import { LanguageProvider } from '../../i18n/LanguageProvider'
import * as payoutService from '../../services/payoutService'
import type { Payout } from '../../types/payouts'
import type { AppRole } from '../../types/roles'
import { AuthContext, type AuthContextValue } from '../auth/authContext'
import { PayoutCreatePage } from './PayoutCreatePage'
import { PayoutDetailPage } from './PayoutDetailPage'
import { PayoutsPage } from './PayoutsPage'

const caseId = '3fa85f64-5717-4562-b3fc-2c963f66afa6'

const payout = (over: Partial<Payout> = {}): Payout => ({
  id: 'p1', caseId, amount: 1200, currency: null, method: 'BankTransfer', status: 'Authorized', createdAtUtc: null,
  transferReference: null, failureReason: null, closureReconciliationRequired: false, history: [], extra: [], ...over,
})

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
          <Routes>
            <Route path="payouts" element={<PayoutsPage />} />
            <Route path="payouts/new" element={<PayoutCreatePage />} />
            <Route path="payouts/:payoutId" element={<PayoutDetailPage />} />
          </Routes>
        </LanguageProvider>
      </MemoryRouter>
    </AuthContext.Provider>,
  )
}

beforeEach(() => {
  vi.restoreAllMocks()
  setLanguage('en')
})

describe('PayoutsPage', () => {
  it('starts the Auditor on the Authorized queue and shows only anonymous columns', async () => {
    const list = vi.spyOn(payoutService, 'listPayouts').mockResolvedValue([payout()])
    renderAt('/payouts', 'PayoutAuditor')
    expect(await screen.findByText('1,200 EGP')).toBeInTheDocument()
    expect(list).toHaveBeenCalledWith('Authorized', 1)
    expect(screen.getByText('3fa85f64')).toBeInTheDocument()
    expect(screen.queryByRole('link', { name: 'New payout request' })).not.toBeInTheDocument()
    expect(screen.getByRole('link', { name: 'Open' })).toHaveAttribute('href', '/payouts/p1')
  })

  it('starts the Treasurer on the AuditApproved queue', async () => {
    const list = vi.spyOn(payoutService, 'listPayouts').mockResolvedValue([])
    renderAt('/payouts', 'Treasurer')
    expect(await screen.findByText('There are no payouts in this list.')).toBeInTheDocument()
    expect(list).toHaveBeenCalledWith('AuditApproved', 1)
  })

  it('shows the Manager everything, with a link to create one, and reloads when the filter changes', async () => {
    const list = vi.spyOn(payoutService, 'listPayouts').mockResolvedValue([payout()])
    renderAt('/payouts', 'Manager')
    expect(await screen.findByRole('link', { name: 'New payout request' })).toHaveAttribute('href', '/payouts/new')
    expect(list).toHaveBeenCalledWith('', 1)
    await userEvent.selectOptions(screen.getByLabelText('Payout status'), 'Failed')
    await waitFor(() => expect(list).toHaveBeenLastCalledWith('Failed', 1))
  })

  it('shows the server message and retries', async () => {
    const list = vi.spyOn(payoutService, 'listPayouts').mockRejectedValueOnce(new Error('Server is down.')).mockResolvedValue([payout()])
    renderAt('/payouts', 'Manager')
    expect(await screen.findByText('Server is down.')).toBeInTheDocument()
    await userEvent.click(screen.getByRole('button', { name: 'Try again' }))
    expect(await screen.findByText('1,200 EGP')).toBeInTheDocument()
    expect(list).toHaveBeenCalledTimes(2)
  })
})

describe('PayoutCreatePage', () => {
  it('validates before asking for confirmation', async () => {
    const create = vi.spyOn(payoutService, 'createPayout')
    renderAt('/payouts/new', 'Manager')
    await userEvent.click(screen.getByRole('button', { name: 'Review request' }))
    expect(screen.getByText('Enter the case ID.')).toBeInTheDocument()
    expect(screen.getByText('Enter a valid amount greater than zero.')).toBeInTheDocument()
    expect(create).not.toHaveBeenCalled()
  })

  it('creates once after confirmation and opens the new payout', async () => {
    const create = vi.spyOn(payoutService, 'createPayout').mockResolvedValue(payout({ id: 'new-1', status: 'Requested' }))
    vi.spyOn(payoutService, 'getPayout').mockResolvedValue(payout({ id: 'new-1', status: 'Requested' }))
    renderAt('/payouts/new', 'Manager')
    await userEvent.type(screen.getByLabelText('Case ID'), caseId)
    await userEvent.type(screen.getByLabelText('Amount'), '1500')
    await userEvent.click(screen.getByRole('button', { name: 'Review request' }))
    expect(create).not.toHaveBeenCalled()
    await userEvent.click(screen.getByRole('button', { name: 'Create request' }))
    expect(create).toHaveBeenCalledTimes(1)
    expect(create).toHaveBeenCalledWith({ caseId, amount: 1500, method: '' })
    expect(await screen.findByRole('heading', { name: 'Payout details' })).toBeInTheDocument()
  })

  it('shows the server message when creation is refused', async () => {
    vi.spyOn(payoutService, 'createPayout').mockRejectedValue(new Error('Case is not funded.'))
    renderAt('/payouts/new', 'Manager')
    await userEvent.type(screen.getByLabelText('Case ID'), caseId)
    await userEvent.type(screen.getByLabelText('Amount'), '10')
    await userEvent.click(screen.getByRole('button', { name: 'Review request' }))
    await userEvent.click(screen.getByRole('button', { name: 'Create request' }))
    expect(await screen.findByText('Case is not funded.')).toBeInTheDocument()
  })
})

describe('PayoutDetailPage', () => {
  it('Manager authorizes a requested payout once, after confirmation, and the button does not come back', async () => {
    const get = vi.spyOn(payoutService, 'getPayout').mockResolvedValue(payout({ status: 'Requested' }))
    const authorize = vi.spyOn(payoutService, 'authorizePayout').mockResolvedValue(payout({ status: 'Authorized' }))
    renderAt('/payouts/p1', 'Manager')
    await userEvent.click(await screen.findByRole('button', { name: 'Authorize payout' }))
    expect(authorize).not.toHaveBeenCalled()
    await userEvent.click(screen.getByRole('button', { name: 'Authorize' }))
    expect(authorize).toHaveBeenCalledTimes(1)
    expect(authorize).toHaveBeenCalledWith('p1', '')
    expect(await screen.findByText('The payout was authorized.')).toBeInTheDocument()
    // The reload still reports the old state: the action stays hidden instead of being offered again.
    await waitFor(() => expect(get).toHaveBeenCalledTimes(2))
    expect(screen.queryByRole('button', { name: 'Authorize payout' })).not.toBeInTheDocument()
  })

  it('offers the next action when the reloaded payout has a new state', async () => {
    vi.spyOn(payoutService, 'getPayout').mockResolvedValueOnce(payout({ status: 'Authorized' })).mockResolvedValue(payout({ status: 'AuditApproved' }))
    vi.spyOn(payoutService, 'approvePayoutAudit').mockResolvedValue(payout({ status: 'AuditApproved' }))
    renderAt('/payouts/p1', 'PayoutAuditor')
    await userEvent.click(await screen.findByRole('button', { name: 'Approve review' }))
    await userEvent.click(screen.getByRole('button', { name: 'Approve' }))
    expect(await screen.findByText('No action is available to you at this stage.')).toBeInTheDocument()
    expect(screen.queryByRole('button', { name: 'Approve review' })).not.toBeInTheDocument()
  })

  it('Auditor must give a reason to return a payout', async () => {
    vi.spyOn(payoutService, 'getPayout').mockResolvedValue(payout({ status: 'Authorized' }))
    const ret = vi.spyOn(payoutService, 'returnPayoutAudit').mockResolvedValue(payout({ status: 'Returned' }))
    renderAt('/payouts/p1', 'PayoutAuditor')
    await userEvent.click(await screen.findByRole('button', { name: 'Return to Manager' }))
    await userEvent.click(screen.getByRole('button', { name: 'Return to Manager' }))
    expect(screen.getByText('Write a comment first.')).toBeInTheDocument()
    expect(ret).not.toHaveBeenCalled()
    await userEvent.type(screen.getByLabelText('Reason for returning'), 'Amount mismatch')
    await userEvent.click(screen.getByRole('button', { name: 'Return to Manager' }))
    expect(ret).toHaveBeenCalledTimes(1)
    expect(ret).toHaveBeenCalledWith('p1', 'Amount mismatch')
  })

  it('Auditor gets no Treasurer or Manager actions', async () => {
    vi.spyOn(payoutService, 'getPayout').mockResolvedValue(payout({ status: 'Authorized' }))
    renderAt('/payouts/p1', 'PayoutAuditor')
    await screen.findByRole('button', { name: 'Approve review' })
    for (const name of ['Execute payout', 'Mark as failed', 'Retry payout', 'Authorize payout', 'Reconcile case closure']) {
      expect(screen.queryByRole('button', { name })).not.toBeInTheDocument()
    }
  })

  it('Treasurer executes with a transfer reference, and the reference is required', async () => {
    vi.spyOn(payoutService, 'getPayout').mockResolvedValue(payout({ status: 'AuditApproved' }))
    const execute = vi.spyOn(payoutService, 'executePayout').mockResolvedValue(payout({ status: 'Executed' }))
    renderAt('/payouts/p1', 'Treasurer')
    await userEvent.click(await screen.findByRole('button', { name: 'Execute payout' }))
    await userEvent.click(screen.getByRole('button', { name: 'Execute payout' }))
    expect(screen.getByText('Write a comment first.')).toBeInTheDocument()
    expect(execute).not.toHaveBeenCalled()
    await userEvent.type(screen.getByLabelText('Transfer reference'), 'TX-77')
    await userEvent.click(screen.getByRole('button', { name: 'Execute payout' }))
    expect(execute).toHaveBeenCalledTimes(1)
    expect(execute).toHaveBeenCalledWith('p1', 'TX-77')
  })

  it('Treasurer marks a payout failed after confirmation, and can retry a failed one', async () => {
    vi.spyOn(payoutService, 'getPayout').mockResolvedValueOnce(payout({ status: 'AuditApproved' })).mockResolvedValue(payout({ status: 'Failed' }))
    const fail = vi.spyOn(payoutService, 'failPayout').mockResolvedValue(payout({ status: 'Failed' }))
    const retry = vi.spyOn(payoutService, 'retryPayout').mockResolvedValue(payout({ status: 'AuditApproved' }))
    renderAt('/payouts/p1', 'Treasurer')
    await userEvent.click(await screen.findByRole('button', { name: 'Mark as failed' }))
    expect(fail).not.toHaveBeenCalled()
    await userEvent.click(screen.getByRole('button', { name: 'Mark as failed' }))
    expect(fail).toHaveBeenCalledWith('p1')
    await userEvent.click(await screen.findByRole('button', { name: 'Retry payout' }))
    await userEvent.click(screen.getByRole('button', { name: 'Retry' }))
    expect(retry).toHaveBeenCalledTimes(1)
  })

  it('shows the Treasurer only case ID and amount facts, with no history or extra fields', async () => {
    vi.spyOn(payoutService, 'getPayout').mockResolvedValue(
      payout({ status: 'AuditApproved', history: [[{ key: 'step', value: 'Authorized' }]], extra: [{ key: 'authorizedBy', value: 'someone' }] }),
    )
    renderAt('/payouts/p1', 'Treasurer')
    expect(await screen.findByText('1,200 EGP')).toBeInTheDocument()
    expect(screen.getByText(caseId)).toBeInTheDocument()
    expect(screen.queryByText('Approval history')).not.toBeInTheDocument()
    expect(screen.queryByText('Other details')).not.toBeInTheDocument()
    expect(screen.queryByText('someone')).not.toBeInTheDocument()
  })

  it('shows the Manager approval history and other details', async () => {
    vi.spyOn(payoutService, 'getPayout').mockResolvedValue(
      payout({ status: 'Authorized', history: [[{ key: 'step', value: 'Authorized' }]], extra: [{ key: 'authorizedBy', value: 'someone' }] }),
    )
    renderAt('/payouts/p1', 'Manager')
    expect(await screen.findByText('Approval history')).toBeInTheDocument()
    expect(screen.getByText('someone')).toBeInTheDocument()
  })

  it('offers reconcile only to the Manager and only when the API requires it', async () => {
    vi.spyOn(payoutService, 'getPayout').mockResolvedValue(payout({ status: 'Executed', closureReconciliationRequired: true }))
    const reconcile = vi.spyOn(payoutService, 'reconcilePayoutClosure').mockResolvedValue(payout({ status: 'Executed' }))
    renderAt('/payouts/p1', 'Manager')
    expect(await screen.findByText(/closing the case did not finish/)).toBeInTheDocument()
    await userEvent.click(screen.getByRole('button', { name: 'Reconcile case closure' }))
    expect(reconcile).not.toHaveBeenCalled()
    await userEvent.click(screen.getByRole('button', { name: 'Retry closure' }))
    expect(reconcile).toHaveBeenCalledWith('p1')
  })

  it('hides reconcile from the Treasurer even when the API requires it', async () => {
    vi.spyOn(payoutService, 'getPayout').mockResolvedValue(payout({ status: 'Executed', closureReconciliationRequired: true }))
    renderAt('/payouts/p1', 'Treasurer')
    expect(await screen.findByText('No action is available to you at this stage.')).toBeInTheDocument()
    expect(screen.queryByRole('button', { name: 'Reconcile case closure' })).not.toBeInTheDocument()
  })

  it('shows the server message when an action is refused and keeps the action available', async () => {
    vi.spyOn(payoutService, 'getPayout').mockResolvedValue(payout({ status: 'Authorized' }))
    vi.spyOn(payoutService, 'approvePayoutAudit').mockRejectedValue(new Error('You authorized this payout.'))
    renderAt('/payouts/p1', 'PayoutAuditor')
    await userEvent.click(await screen.findByRole('button', { name: 'Approve review' }))
    await userEvent.click(screen.getByRole('button', { name: 'Approve' }))
    expect(await screen.findByText('You authorized this payout.')).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Approve' })).toBeEnabled()
  })

  it('marks the position in the chain and explains a returned payout', async () => {
    vi.spyOn(payoutService, 'getPayout').mockResolvedValue(payout({ status: 'Returned' }))
    renderAt('/payouts/p1', 'Manager')
    expect(await screen.findByText(/returned this payout to the Manager/)).toBeInTheDocument()
  })

  it('shows a not found message from the server', async () => {
    vi.spyOn(payoutService, 'getPayout').mockRejectedValue(new Error('Payout not found.'))
    renderAt('/payouts/p1', 'Manager')
    expect(await screen.findByText('Payout not found.')).toBeInTheDocument()
  })
})

describe('PayoutActions lock', () => {
  it('offers fail again when a retried payout reaches the same state a second time', async () => {
    const get = vi.spyOn(payoutService, 'getPayout')
      .mockResolvedValueOnce(payout({ status: 'AuditApproved' }))
      .mockResolvedValueOnce(payout({ status: 'Failed' }))
      .mockResolvedValueOnce(payout({ status: 'AuditApproved' }))
      .mockResolvedValue(payout({ status: 'AuditApproved' }))
    vi.spyOn(payoutService, 'failPayout').mockResolvedValue(payout({ status: 'Failed' }))
    vi.spyOn(payoutService, 'retryPayout').mockResolvedValue(payout({ status: 'AuditApproved' }))
    renderAt('/payouts/p1', 'Treasurer')
    await userEvent.click(await screen.findByRole('button', { name: 'Mark as failed' }))
    await userEvent.click(screen.getByRole('button', { name: 'Mark as failed' }))
    await userEvent.click(await screen.findByRole('button', { name: 'Retry payout' }))
    await userEvent.click(screen.getByRole('button', { name: 'Retry' }))
    expect(await screen.findByRole('button', { name: 'Mark as failed' })).toBeInTheDocument()
    expect(get).toHaveBeenCalledTimes(3)
  })

  it('lets the person refresh by hand while the state has not changed', async () => {
    const get = vi.spyOn(payoutService, 'getPayout').mockResolvedValue(payout({ status: 'Authorized' }))
    vi.spyOn(payoutService, 'approvePayoutAudit').mockResolvedValue(payout({ status: 'Authorized' }))
    renderAt('/payouts/p1', 'PayoutAuditor')
    await userEvent.click(await screen.findByRole('button', { name: 'Approve review' }))
    await userEvent.click(screen.getByRole('button', { name: 'Approve' }))
    await userEvent.click(await screen.findByRole('button', { name: 'Refresh status' }))
    await waitFor(() => expect(get).toHaveBeenCalledTimes(3))
  })
})
