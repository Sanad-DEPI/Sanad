import { render, screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter, Route, Routes } from 'react-router-dom'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { setLanguage } from '../../app/i18n/languageStore'
import { LanguageProvider } from '../../i18n/LanguageProvider'
import { validatePartial } from '../../lib/needForm'
import { emptySurvey } from '../../lib/survey'
import * as service from '../../services/staffService'
import type { CaseDetail, CaseDocument } from '../../types/beneficiary'
import { ReviewerCasePage } from './ReviewerCasePage'

const detail: CaseDetail = {
  id: 'c1',
  status: 'PendingReview',
  createdAtUtc: '2026-12-01T10:00:00Z',
  submittedAtUtc: '2026-12-02T10:00:00Z',
  statusNote: null,
  survey: emptySurvey(),
  history: [],
  approvals: [],
  fieldAssessmentApproved: true,
}

const doc = (over: Partial<CaseDocument>): CaseDocument => ({
  id: 'd1',
  type: 'ID',
  status: 'Pending',
  rejectionReason: null,
  uploadedAtUtc: '2026-12-01T10:00:00Z',
  fileName: 'id.pdf',
  familyMemberId: null,
  ...over,
})

function renderPage(item: CaseDetail, docs: CaseDocument[] = [], documentLoads?: CaseDocument[][]) {
  vi.spyOn(service, 'getStaffCase').mockResolvedValue(item)
  const loadDocuments = vi.spyOn(service, 'listCaseDocuments')
  if (documentLoads) {
    for (const list of documentLoads) loadDocuments.mockResolvedValueOnce(list)
  } else {
    loadDocuments.mockResolvedValue(docs)
  }
  vi.spyOn(service, 'listReviewerNeeds').mockResolvedValue([{ id: 'n1', description: 'Wheelchair', category: 'Medical', partialSuitable: null, partialReason: null }])
  return render(
    <MemoryRouter initialEntries={['/reviewer/cases/c1']}>
      <LanguageProvider>
        <Routes>
          <Route path="reviewer/cases/:caseId" element={<ReviewerCasePage />} />
        </Routes>
      </LanguageProvider>
    </MemoryRouter>,
  )
}

describe('ReviewerCasePage', () => {
  beforeEach(() => {
    vi.restoreAllMocks()
    setLanguage('en')
  })

  it('shows documents and the document-verification step but no survey', async () => {
    renderPage(detail, [doc({ status: 'Verified' })])
    expect(await screen.findByRole('button', { name: 'Approve step' })).toBeInTheDocument()
    expect(await screen.findByRole('button', { name: 'Open file' })).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Approve step' })).toBeEnabled()
    expect(screen.queryByText('Survey')).not.toBeInTheDocument()
  })

  it('does not offer case approval before field assessment is approved', async () => {
    renderPage({ ...detail, fieldAssessmentApproved: false })

    expect(await screen.findByText('You may review the documents, but cannot approve document verification until the Field Officer approves the assessment.')).toBeInTheDocument()
    expect(screen.queryByRole('button', { name: 'Approve step' })).not.toBeInTheDocument()
    expect(screen.queryByRole('button', { name: 'Reject step' })).not.toBeInTheDocument()
  })

  it('shows needs without any price, funding or funding status', async () => {
    renderPage(detail)
    expect(await screen.findByText('Wheelchair')).toBeInTheDocument()
    expect(screen.queryByText(/price/i)).not.toBeInTheDocument()
    expect(screen.queryByText(/funded|funding/i)).not.toBeInTheDocument()
  })

  it('blocks case approval while documents are unverified but still allows rejection', async () => {
    const record = vi.spyOn(service, 'recordApproval')
    renderPage(detail, [doc({}), doc({ id: 'd2', status: 'Verified' })])
    expect(await screen.findByText(/Documents still requiring review: 1/)).toBeInTheDocument()
    const approve = screen.getByRole('button', { name: 'Approve step' })
    expect(approve).toBeDisabled()
    expect(screen.getByRole('button', { name: 'Reject step' })).toBeEnabled()

    await userEvent.click(approve)
    expect(screen.queryByRole('alertdialog')).not.toBeInTheDocument()
    expect(record).not.toHaveBeenCalled()
  })

  it('enables approval after the reviewer verifies the remaining document', async () => {
    const verify = vi.spyOn(service, 'verifyDocument').mockResolvedValue(doc({ status: 'Verified' }))
    renderPage(detail, [], [[doc({ status: 'Draft' })], [doc({ status: 'Verified' })]])

    expect(await screen.findByRole('button', { name: 'Approve step' })).toBeDisabled()
    await userEvent.click(await screen.findByRole('button', { name: 'Verify' }))
    expect(verify).toHaveBeenCalledWith('d1')
    await waitFor(() => expect(screen.getByRole('button', { name: 'Approve step' })).toBeEnabled())
  })

  it('shows a readable Arabic message without internal document identifiers when approval is blocked', async () => {
    setLanguage('ar')
    vi.spyOn(service, 'recordApproval').mockRejectedValue(
      new Error('Required documents must be verified before document approval: ID:abc123, Medical, Housing.'),
    )
    renderPage(detail, [doc({ status: 'Verified' })])

    await userEvent.click(await screen.findByRole('button', { name: 'اعتماد الخطوة' }))
    await userEvent.click(screen.getByRole('button', { name: 'اعتماد الخطوة' }))

    expect(await screen.findByText('لا يمكن اعتماد خطوة التحقق قبل توثيق المستندات المطلوبة.')).toBeInTheDocument()
    expect(screen.queryByText(/abc123|Required documents must be verified/)).not.toBeInTheDocument()
  })

  it('hides the step actions once a decision is recorded', async () => {
    renderPage({ ...detail, approvals: [{ step: 'DocumentVerification', decision: 'Approved', comment: null, atUtc: null }] })
    expect(await screen.findByText('Decision recorded:')).toBeInTheDocument()
    expect(screen.queryByRole('button', { name: 'Approve step' })).not.toBeInTheDocument()
    expect(screen.queryByRole('button', { name: 'Reject step' })).not.toBeInTheDocument()
  })

  it('offers no step actions when the case is not waiting for review', async () => {
    renderPage({ ...detail, status: 'Approved' })
    expect(await screen.findByText(/cannot be recorded/)).toBeInTheDocument()
    expect(screen.queryByRole('button', { name: 'Approve step' })).not.toBeInTheDocument()
  })

  it('requires a reason before rejecting the step, then sends it once', async () => {
    const record = vi.spyOn(service, 'recordApproval').mockResolvedValue(detail)
    renderPage(detail)
    await userEvent.click(await screen.findByRole('button', { name: 'Reject step' }))
    await userEvent.click(screen.getByRole('button', { name: 'Reject step' }))
    expect(screen.getByText('Write a comment first.')).toBeInTheDocument()
    expect(record).not.toHaveBeenCalled()
    await userEvent.type(screen.getByLabelText('Reason for rejecting'), 'Documents are unreadable')
    await userEvent.click(screen.getByRole('button', { name: 'Reject step' }))
    expect(record).toHaveBeenCalledTimes(1)
    expect(record).toHaveBeenCalledWith('c1', 'DocumentVerification', 'Rejected', 'Documents are unreadable')
  })

  it('approves without a comment after confirmation', async () => {
    const record = vi.spyOn(service, 'recordApproval').mockResolvedValue(detail)
    renderPage(detail, [doc({ status: 'Verified' })])
    await userEvent.click(await screen.findByRole('button', { name: 'Approve step' }))
    await userEvent.click(screen.getByRole('button', { name: 'Approve step' }))
    expect(record).toHaveBeenCalledWith('c1', 'DocumentVerification', 'Approved', '')
  })

  it('requires a reason to reject a document', async () => {
    const reject = vi.spyOn(service, 'rejectDocument').mockResolvedValue(doc({ status: 'Rejected' }))
    renderPage(detail, [doc({})])
    await userEvent.click(await screen.findByRole('button', { name: 'Reject' }))
    const dialog = screen.getByRole('alertdialog')
    await userEvent.click(within(dialog).getByRole('button', { name: 'Reject' }))
    expect(screen.getByText('Write a comment first.')).toBeInTheDocument()
    expect(reject).not.toHaveBeenCalled()
    await userEvent.type(screen.getByLabelText('Reason for rejecting'), 'Blurry scan')
    await userEvent.click(within(dialog).getByRole('button', { name: 'Reject' }))
    expect(reject).toHaveBeenCalledWith('d1', 'Blurry scan')
  })

  it('offers verify and reject for draft or pending-review documents only', async () => {
    renderPage(detail, [
      doc({ status: 'Draft' }),
      doc({ id: 'd2', status: 'PendingReview' }),
      doc({ id: 'd3', status: 'Verified' }),
    ])
    expect(await screen.findAllByRole('button', { name: 'Open file' })).toHaveLength(3)
    expect(screen.getAllByRole('button', { name: 'Verify' })).toHaveLength(2)
    expect(screen.getAllByRole('button', { name: 'Reject' })).toHaveLength(2)
  })
})

describe('validatePartial', () => {
  it('needs an answer and a reason', () => {
    expect(validatePartial('', 'why')).toBe('choiceRequired')
    expect(validatePartial('yes', '   ')).toBe('reasonRequired')
    expect(validatePartial('no', 'Family can cover it')).toBeNull()
  })
})
