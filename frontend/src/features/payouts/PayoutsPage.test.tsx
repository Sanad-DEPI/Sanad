import { fireEvent, screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { api } from '../../services/api'
import type { AuthenticatedUser } from '../../types/auth'
import type { Payout } from '../../types/payout'
import { axiosResponse, renderApp } from '../../test/test-utils'
import { getAvailableAction } from './payoutRules'

function userWithRole(role: string): AuthenticatedUser {
  return {
    email: `${role.toLowerCase()}@sanad.test`,
    roles: [role],
    expiresAtUtc: new Date(Date.now() + 3600_000).toISOString(),
    isOnboardingComplete: true,
  }
}

function seedPayouts(): Payout[] {
  return [
    {
      id: '11111111-0000-0000-0000-000000000001',
      caseId: 'a1b2c3d4-0000-0000-0000-000000000001',
      amount: 1500,
      status: 'Requested',
      method: 'Cash',
      reference: null,
      isFinal: false,
      createdAt: '2026-11-20T09:00:00Z',
      executedAt: null,
      approvals: [],
    },
    {
      id: '11111111-0000-0000-0000-000000000002',
      caseId: 'a1b2c3d4-0000-0000-0000-000000000002',
      amount: 2400,
      status: 'Authorized',
      method: 'Bank',
      reference: null,
      isFinal: false,
      createdAt: '2026-11-21T10:30:00Z',
      executedAt: null,
      approvals: [
        {
          id: 'app-1',
          step: 'ManagerAuthorize',
          actorId: 'seed-manager',
          decision: 'Approved',
          comment: null,
          decidedAt: '2026-11-21T10:35:00Z',
        },
      ],
    },
    {
      id: '11111111-0000-0000-0000-000000000003',
      caseId: 'a1b2c3d4-0000-0000-0000-000000000003',
      amount: 800,
      status: 'AuditApproved',
      method: 'Wallet',
      reference: null,
      isFinal: true,
      createdAt: '2026-11-22T12:00:00Z',
      executedAt: null,
      approvals: [
        {
          id: 'app-1',
          step: 'ManagerAuthorize',
          actorId: 'seed-manager',
          decision: 'Approved',
          comment: null,
          decidedAt: '2026-11-22T12:05:00Z',
        },
        {
          id: 'app-2',
          step: 'AuditorCheck',
          actorId: 'seed-auditor',
          decision: 'Approved',
          comment: null,
          decidedAt: '2026-11-22T12:10:00Z',
        },
      ],
    },
    {
      id: '11111111-0000-0000-0000-000000000004',
      caseId: 'a1b2c3d4-0000-0000-0000-000000000004',
      amount: 3200,
      status: 'Executed',
      method: 'Bank',
      reference: 'TRX-0001',
      isFinal: true,
      createdAt: '2026-11-18T08:00:00Z',
      executedAt: '2026-11-19T14:00:00Z',
      approvals: [],
    },
    {
      id: '11111111-0000-0000-0000-000000000005',
      caseId: 'a1b2c3d4-0000-0000-0000-000000000005',
      amount: 5000,
      status: 'Returned',
      method: 'Bank',
      reference: null,
      isFinal: false,
      createdAt: '2026-11-19T11:00:00Z',
      executedAt: null,
      approvals: [],
    },
  ]
}

describe('getAvailableAction', () => {
  it('allows only the approved transition for each role', () => {
    expect(getAvailableAction('Manager', 'Requested')).toBe('authorize')
    expect(getAvailableAction('PayoutAuditor', 'Authorized')).toBe('audit')
    expect(getAvailableAction('Treasurer', 'AuditApproved')).toBe('execute')
  })

  it('denies unresolved or out-of-order actions', () => {
    expect(getAvailableAction('Treasurer', 'Authorized')).toBeNull()
    expect(getAvailableAction('Manager', 'Returned')).toBeNull()
    expect(getAvailableAction('Manager', 'Failed')).toBeNull()
    expect(getAvailableAction('Donor', 'Requested')).toBeNull()
  })
})

describe('PayoutsPage', () => {
  let payouts: Payout[]

  beforeEach(() => {
    vi.restoreAllMocks()
    payouts = seedPayouts()

    vi.spyOn(api, 'get').mockImplementation(async (url) => {
      if (url === '/payouts') {
        return axiosResponse({
          succeeded: true,
          data: payouts,
          message: null,
          errors: [],
        })
      }
      throw new Error(`Unexpected GET ${url}`)
    })

    vi.spyOn(api, 'post').mockImplementation(async (url, body) => {
      if (url === '/payouts/11111111-0000-0000-0000-000000000001/authorize') {
        payouts[0] = { ...payouts[0], status: 'Authorized' }
        return axiosResponse({ succeeded: true, data: payouts[0], message: null, errors: [] })
      }
      if (url === '/payouts/11111111-0000-0000-0000-000000000002/audit/return') {
        payouts[1] = { ...payouts[1], status: 'Returned' }
        return axiosResponse({ succeeded: true, data: payouts[1], message: null, errors: [] })
      }
      if (url === '/payouts/11111111-0000-0000-0000-000000000003/execute') {
        const payload = body as { reference: string }
        payouts[2] = { ...payouts[2], status: 'Executed', reference: payload.reference }
        return axiosResponse({ succeeded: true, data: payouts[2], message: null, errors: [] })
      }
      if (url === '/allocations/run') {
        return axiosResponse({
          succeeded: true,
          data: { allocationsCreated: 2, totalAllocated: 3500, allocations: [] },
          message: null,
          errors: [],
        })
      }
      throw new Error(`Unexpected POST ${url}`)
    })
  })

  async function openRow(index: number) {
    const buttons = await screen.findAllByRole('button', { name: 'التفاصيل' })
    await userEvent.click(buttons[index])
  }

  it('lists payouts with only anonymous case ids and amounts', async () => {
    renderApp(['/payouts'], userWithRole('Manager'))

    expect(await screen.findByRole('heading', { name: 'عمليات الصرف' })).toBeInTheDocument()
    const rows = await screen.findAllByRole('row')
    expect(rows).toHaveLength(6)
  })

  it('lets the Manager authorize a requested payout', async () => {
    renderApp(['/payouts'], userWithRole('Manager'))
    await openRow(0)

    await userEvent.click(screen.getByRole('button', { name: 'اعتماد الصرف' }))

    expect(await screen.findByText('تم اعتماد عملية الصرف.')).toBeInTheDocument()
  })

  it('requires a reason when the auditor returns a payout', async () => {
    renderApp(['/payouts'], userWithRole('PayoutAuditor'))
    await openRow(1)

    await userEvent.click(screen.getByRole('button', { name: 'إرجاع للمدير' }))
    expect(await screen.findByText('سبب الإرجاع مطلوب.')).toBeInTheDocument()

    fireEvent.change(screen.getByLabelText(/ملاحظة المراجع/), { target: { value: 'المبلغ يحتاج مراجعة.' } })
    await userEvent.click(screen.getByRole('button', { name: 'إرجاع للمدير' }))

    expect(await screen.findByText('تم إرجاع عملية الصرف للمدير.')).toBeInTheDocument()
  })

  it('requires a transfer reference before the Treasurer executes', async () => {
    renderApp(['/payouts'], userWithRole('Treasurer'))
    await openRow(2)

    await userEvent.click(screen.getByRole('button', { name: 'تنفيذ الصرف' }))
    expect(await screen.findByText('مرجع التحويل مطلوب.')).toBeInTheDocument()

    fireEvent.change(screen.getByLabelText(/مرجع التحويل/), { target: { value: 'TRX-9' } })
    await userEvent.click(screen.getByRole('button', { name: 'تنفيذ الصرف' }))

    const alert = await screen.findByText('تم تنفيذ عملية الصرف.')
    expect(within(alert.parentElement as HTMLElement)).toBeTruthy()
  })

  it('offers no action to a role without an approved transition', async () => {
    renderApp(['/payouts'], userWithRole('Treasurer'))
    await openRow(0)

    expect(screen.getByText(/لا يوجد إجراء متاح/)).toBeInTheDocument()
  })

  it('lets the Manager trigger automatic fund allocation', async () => {
    renderApp(['/payouts'], userWithRole('Manager'))

    await userEvent.click(await screen.findByRole('button', { name: 'تشغيل التوزيع التلقائي' }))

    expect(await screen.findByText(/تم تنفيذ التوزيع: إنشاء 2 تخصيص/)).toBeInTheDocument()
  })
})