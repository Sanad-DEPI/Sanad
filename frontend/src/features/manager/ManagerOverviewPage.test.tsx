import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter } from 'react-router-dom'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { setLanguage } from '../../app/i18n/languageStore'
import { LanguageProvider } from '../../i18n/LanguageProvider'
import * as manager from '../../services/managerService'
import { ManagerOverviewPage } from './ManagerOverviewPage'

const dashboard = {
  cases: { total: 10, byStatus: { Draft: 2, PendingReview: 5, Approved: 3 } },
  donations: { totalAmount: 1500, count: 4 },
  needsAttention: { pendingPayouts: 2, casesAwaitingDecision: 0 },
}

function renderPage() {
  return render(
    <MemoryRouter>
      <LanguageProvider>
        <ManagerOverviewPage />
      </LanguageProvider>
    </MemoryRouter>,
  )
}

describe('ManagerOverviewPage', () => {
  beforeEach(() => {
    vi.restoreAllMocks()
    setLanguage('en')
  })

  it('loads the overall summary first and shows the returned sections', async () => {
    const get = vi.spyOn(manager, 'getDashboard').mockResolvedValue(dashboard)
    renderPage()
    expect(await screen.findByRole('heading', { name: 'Cases' })).toBeInTheDocument()
    expect(screen.getByRole('heading', { name: 'Donations' })).toBeInTheDocument()
    expect(get).toHaveBeenCalledWith({})
    expect(screen.getByText('1,500 EGP')).toBeInTheDocument()
    expect(screen.getAllByRole('progressbar')).toHaveLength(3)
  })

  it('links attention items to their page and hides zero counts', async () => {
    vi.spyOn(manager, 'getDashboard').mockResolvedValue(dashboard)
    renderPage()
    const link = await screen.findByRole('link', { name: /Pending payouts: 2/ })
    expect(link).toHaveAttribute('href', '/payouts')
    expect(screen.queryByText(/Cases awaiting decision/)).not.toBeInTheDocument()
  })

  it('says so when nothing needs attention', async () => {
    vi.spyOn(manager, 'getDashboard').mockResolvedValue({ cases: { total: 1 } })
    renderPage()
    expect(await screen.findByText('Nothing needs your attention right now.')).toBeInTheDocument()
  })

  it('translates known summary labels when Arabic is selected', async () => {
    setLanguage('ar')
    vi.spyOn(manager, 'getDashboard').mockResolvedValue({
      totalFamilies: 12,
      activeFamilies: 9,
      totalCases: 7,
      casesAwaitingReview: 3,
      generatedAtUtc: '2026-12-09T00:00:00Z',
    })
    renderPage()

    expect(await screen.findByText('إجمالي الأسر')).toBeInTheDocument()
    expect(screen.getByText('حالات بانتظار المراجعة')).toBeInTheDocument()
    expect(screen.queryByText('Total families')).not.toBeInTheDocument()
  })

  it('translates dashboard detail fields, section names, and case statuses', async () => {
    setLanguage('ar')
    vi.spyOn(manager, 'getDashboard').mockResolvedValue({
      casesByStatus: [{ status: 'PendingReview', count: 2 }],
      documents: { totalCount: 3, pendingReviewCount: 1, verifiedCount: 1, rejectedCount: 1 },
      notifications: { queuedCount: 1, sentCount: 1, failedCount: 1 },
      operational: {
        pendingCaseReviews: 1,
        pendingDocumentReviews: 1,
        pendingNeedsCount: 1,
        pendingPayoutApprovals: 1,
        payoutsRequiringReconciliation: 1,
        failedNotifications: 1,
      },
    })
    renderPage()

    expect(await screen.findByRole('heading', { name: 'ملخص التشغيل' })).toBeInTheDocument()
    expect(screen.getByText('مستندات مرفوضة')).toBeInTheDocument()
    expect(screen.getByText('إشعارات تم إرسالها')).toBeInTheDocument()
    expect(screen.getByText('طلبات صرف بانتظار الاعتماد')).toBeInTheDocument()
    expect(screen.getByText('قيد المراجعة')).toBeInTheDocument()
    expect(screen.queryByText('Rejected count')).not.toBeInTheDocument()
  })

  it('sends the chosen period as UTC, with the end day included', async () => {
    const get = vi.spyOn(manager, 'getDashboard').mockResolvedValue(dashboard)
    renderPage()
    await screen.findByRole('heading', { name: 'Cases' })
    await userEvent.type(screen.getByLabelText('From'), '2026-12-01')
    await userEvent.type(screen.getByLabelText('To'), '2026-12-09')
    await userEvent.click(screen.getByRole('button', { name: 'Show period' }))
    expect(get).toHaveBeenLastCalledWith({ from: '2026-12-01T00:00:00.000Z', to: '2026-12-10T00:00:00.000Z' })
  })

  it('does not send a reversed period', async () => {
    const get = vi.spyOn(manager, 'getDashboard').mockResolvedValue(dashboard)
    renderPage()
    await screen.findByRole('heading', { name: 'Cases' })
    const calls = get.mock.calls.length
    const from = screen.getByLabelText('From')
    const to = screen.getByLabelText('To')
    await userEvent.type(to, '2026-12-01')
    await userEvent.type(from, '2026-12-09')
    await userEvent.click(screen.getByRole('button', { name: 'Show period' }))
    expect(screen.getByText('The start date must not be after the end date.')).toBeInTheDocument()
    expect(get.mock.calls.length).toBe(calls)
  })

  it('shows the server message and a retry when the dashboard fails', async () => {
    vi.spyOn(manager, 'getDashboard').mockRejectedValue(new Error('Dashboard unavailable.'))
    renderPage()
    expect(await screen.findByText('Dashboard unavailable.')).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Try again' })).toBeInTheDocument()
  })
})
