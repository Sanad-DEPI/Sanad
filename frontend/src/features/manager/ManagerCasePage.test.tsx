import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter, Route, Routes } from 'react-router-dom'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { setLanguage } from '../../app/i18n/languageStore'
import { LanguageProvider } from '../../i18n/LanguageProvider'
import { emptySurvey } from '../../lib/survey'
import * as manager from '../../services/managerService'
import * as staff from '../../services/staffService'
import type { CaseDetail } from '../../types/beneficiary'
import type { ScoreResult } from '../../types/manager'
import { ManagerCasePage } from './ManagerCasePage'

const detail: CaseDetail = {
  id: 'c1',
  status: 'PendingReview',
  createdAtUtc: null,
  submittedAtUtc: '2026-12-02T10:00:00Z',
  statusNote: null,
  survey: emptySurvey(),
  history: [],
  approvals: [],
}

const score: ScoreResult = { score: 72.5, priorityBand: 'High', recommendation: 'Eligible', calculatedAtUtc: '2026-12-03T10:00:00Z', extras: [], breakdown: [] }

function renderPage(item: CaseDetail = detail, latest: ScoreResult | null = score) {
  vi.spyOn(staff, 'getStaffCase').mockResolvedValue(item)
  vi.spyOn(manager, 'getLatestScore').mockResolvedValue({ score: latest })
  return render(
    <MemoryRouter initialEntries={['/manager/cases/c1']}>
      <LanguageProvider>
        <Routes>
          <Route path="manager/cases/:caseId" element={<ManagerCasePage />} />
        </Routes>
      </LanguageProvider>
    </MemoryRouter>,
  )
}

describe('ManagerCasePage', () => {
  beforeEach(() => {
    vi.restoreAllMocks()
    setLanguage('en')
  })

  it('shows score, priority band and recommendation as returned, and says the score is advice', async () => {
    renderPage()
    expect(await screen.findByText('72.5')).toBeInTheDocument()
    expect(screen.getByText('High')).toBeInTheDocument()
    expect(screen.getByText('Eligible')).toBeInTheDocument()
    expect(screen.getByText(/The score is a recommendation/)).toBeInTheDocument()
  })

  it('says so when no score exists yet and offers to calculate it', async () => {
    renderPage(detail, null)
    expect(await screen.findByText('No score has been calculated for this case yet.')).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Calculate score' })).toBeInTheDocument()
  })

  it('shows no survey section when the API returns none', async () => {
    renderPage()
    await screen.findByText('72.5')
    expect(screen.queryByText('Survey')).not.toBeInTheDocument()
  })

  it('needs a reason, then calculates once and reloads the latest score', async () => {
    const calculate = vi.spyOn(manager, 'calculateScore').mockResolvedValue(score)
    renderPage()
    await userEvent.click(await screen.findByRole('button', { name: 'Recalculate score' }))
    await userEvent.click(screen.getByRole('button', { name: 'Calculate score' }))
    expect(screen.getByText('Write a comment first.')).toBeInTheDocument()
    expect(calculate).not.toHaveBeenCalled()
    await userEvent.type(screen.getByLabelText('Reason for calculating'), 'Survey corrected')
    await userEvent.click(screen.getByRole('button', { name: 'Calculate score' }))
    expect(calculate).toHaveBeenCalledTimes(1)
    expect(calculate).toHaveBeenCalledWith('c1', 'Survey corrected')
    expect(await screen.findByText('Score calculated.')).toBeInTheDocument()
  })

  it('shows the server message when calculating fails', async () => {
    setLanguage('ar')
    vi.spyOn(manager, 'calculateScore').mockRejectedValue(new Error('There is no active scoring rule set.'))
    renderPage()
    await userEvent.click(await screen.findByRole('button', { name: 'إعادة حساب الدرجة' }))
    await userEvent.type(screen.getByLabelText('سبب الحساب'), 'First run')
    await userEvent.click(screen.getByRole('button', { name: 'حساب الدرجة' }))
    expect(await screen.findByText('لا توجد مجموعة قواعد تقييم نشطة مكتملة مراجعة المدقق. يجب على المدقق الموافقة على إصدار قبل حساب الدرجات.')).toBeInTheDocument()
  })

  it('records the Eligibility step after confirmation', async () => {
    const record = vi.spyOn(staff, 'recordApproval').mockResolvedValue(detail)
    renderPage()
    await userEvent.click(await screen.findByRole('button', { name: 'Approve step' }))
    await userEvent.click(screen.getByRole('button', { name: 'Approve step' }))
    expect(record).toHaveBeenCalledTimes(1)
    expect(record).toHaveBeenCalledWith('c1', 'Eligibility', 'Approved', '')
  })

  it('requires a reason to reject eligibility', async () => {
    const record = vi.spyOn(staff, 'recordApproval').mockResolvedValue(detail)
    renderPage()
    await userEvent.click(await screen.findByRole('button', { name: 'Reject step' }))
    await userEvent.click(screen.getByRole('button', { name: 'Reject step' }))
    expect(record).not.toHaveBeenCalled()
    await userEvent.type(screen.getByLabelText('Reason for rejecting'), 'Income above the limit')
    await userEvent.click(screen.getByRole('button', { name: 'Reject step' }))
    expect(record).toHaveBeenCalledWith('c1', 'Eligibility', 'Rejected', 'Income above the limit')
  })

  it('hides the step actions once eligibility is decided', async () => {
    renderPage({ ...detail, approvals: [{ step: 'Eligibility', decision: 'Approved', comment: null, atUtc: null }] })
    expect(await screen.findByText('Decision recorded:')).toBeInTheDocument()
    expect(screen.queryByRole('button', { name: 'Approve step' })).not.toBeInTheDocument()
  })
})
