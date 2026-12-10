import { render, screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter, Route, Routes } from 'react-router-dom'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { setLanguage } from '../../app/i18n/languageStore'
import { LanguageProvider } from '../../i18n/LanguageProvider'
import { emptySurvey } from '../../lib/survey'
import * as service from '../../services/beneficiaryService'
import type { CaseDetail, CaseDocument } from '../../types/beneficiary'
import { CaseDetailPage } from './CaseDetailPage'
import { validateUpload } from '../../lib/uploadRules'

const base: CaseDetail = {
  id: 'c1',
  status: 'Draft',
  createdAtUtc: '2026-12-01T10:00:00Z',
  submittedAtUtc: null,
  statusNote: null,
  survey: { ...emptySurvey(), familySize: '4' },
  history: [],
  approvals: [],
}

const uploadedDocument: CaseDocument = {
  id: 'd1',
  type: 'ID',
  status: 'Draft',
  rejectionReason: null,
  uploadedAtUtc: '2026-12-01T10:00:00Z',
  fileName: 'identity.pdf',
  familyMemberId: 'm1',
}

function renderWith(detail: CaseDetail, documents: CaseDocument[] = []) {
  vi.spyOn(service, 'getCase').mockResolvedValue(detail)
  vi.spyOn(service, 'listDocuments').mockResolvedValue(documents)
  vi.spyOn(service, 'getMyFamily').mockResolvedValue({ id: 'f', headFullName: null, phoneNumber: null, address: null, governorate: null, isActive: true, members: [] })
  return render(
    <MemoryRouter initialEntries={['/beneficiary/cases/c1']}>
      <LanguageProvider>
        <Routes>
          <Route path="beneficiary/cases/:caseId" element={<CaseDetailPage />} />
        </Routes>
      </LanguageProvider>
    </MemoryRouter>,
  )
}

describe('CaseDetailPage', () => {
  beforeEach(() => {
    vi.restoreAllMocks()
    setLanguage('en')
  })

  it('lets a Draft be edited and submitted, but not withdrawn', async () => {
    renderWith(base)
    expect(await screen.findByRole('button', { name: 'Submit for review' })).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Save changes' })).toBeInTheDocument()
    expect(screen.queryByRole('button', { name: 'Withdraw case' })).not.toBeInTheDocument()
  })

  it('requires explicit confirmation before final submission', async () => {
    const submit = vi.spyOn(service, 'submitCase').mockResolvedValue({ ...base, status: 'PendingReview' })
    renderWith(base)

    await userEvent.click(await screen.findByRole('button', { name: 'Submit for review' }))
    const confirmation = screen.getByRole('alertdialog')
    expect(confirmation).toHaveTextContent('Submit the case for review permanently?')
    expect(confirmation).toHaveTextContent('you cannot edit the survey, upload documents, or delete them')
    expect(submit).not.toHaveBeenCalled()

    await userEvent.click(within(confirmation).getByRole('button', { name: 'Confirm final submission' }))
    expect(submit).toHaveBeenCalledWith('c1')
  })

  it('lets a beneficiary remove an uploaded document before submission after confirmation', async () => {
    const remove = vi.spyOn(service, 'deleteDocument').mockResolvedValue(undefined)
    renderWith(base, [uploadedDocument])

    await userEvent.click(await screen.findByRole('button', { name: 'Delete' }))
    const confirmation = screen.getByRole('alertdialog')
    expect(confirmation).toHaveTextContent('file and an internal record will remain stored')
    expect(remove).not.toHaveBeenCalled()

    await userEvent.click(within(confirmation).getByRole('button', { name: 'Delete' }))
    expect(remove).toHaveBeenCalledWith('d1')
  })

  it('does not offer document edits after submission', async () => {
    renderWith({ ...base, status: 'PendingReview' }, [uploadedDocument])

    expect(await screen.findByText('Documents cannot be uploaded or removed after the case is submitted for review.')).toBeInTheDocument()
    expect(screen.queryByRole('button', { name: 'Delete' })).not.toBeInTheDocument()
    expect(screen.queryByRole('button', { name: 'Upload document' })).not.toBeInTheDocument()
  })

  it('explains in Arabic when required documents block submission', async () => {
    setLanguage('ar')
    vi.spyOn(service, 'submitCase').mockRejectedValue(
      new Error('Required documents must be uploaded before case submission.'),
    )
    renderWith(base)

    await userEvent.click(await screen.findByRole('button', { name: 'تقديم للمراجعة' }))
    await userEvent.click(screen.getByRole('button', { name: 'تأكيد التقديم النهائي' }))

    expect(await screen.findByText('لا يمكن تقديم الحالة قبل رفع جميع المستندات المطلوبة.')).toBeInTheDocument()
  })

  it('makes the survey read-only after submission and offers withdrawal', async () => {
    renderWith({ ...base, status: 'PendingReview' })
    expect(await screen.findByRole('button', { name: 'Withdraw case' })).toBeInTheDocument()
    expect(screen.queryByRole('button', { name: 'Save changes' })).not.toBeInTheDocument()
    expect(screen.queryByRole('button', { name: 'Submit for review' })).not.toBeInTheDocument()
    expect(screen.getByText(/read-only/)).toBeInTheDocument()
  })

  it('offers return to draft for a Rejected case', async () => {
    renderWith({ ...base, status: 'Rejected' })
    expect(await screen.findByRole('button', { name: 'Return to draft and edit' })).toBeInTheDocument()
  })

  it('requires a reason before withdrawing', async () => {
    const withdraw = vi.spyOn(service, 'withdrawCase').mockResolvedValue({ ...base, status: 'Withdrawn' })
    renderWith({ ...base, status: 'PendingReview' })
    await userEvent.click(await screen.findByRole('button', { name: 'Withdraw case' }))
    await userEvent.click(screen.getByRole('button', { name: 'Withdraw case' }))
    expect(screen.getByText('Write a comment first.')).toBeInTheDocument()
    expect(withdraw).not.toHaveBeenCalled()
    await userEvent.type(screen.getByLabelText('Reason for withdrawing'), 'No longer needed')
    await userEvent.click(screen.getByRole('button', { name: 'Withdraw case' }))
    expect(withdraw).toHaveBeenCalledWith('c1', 'No longer needed')
  })
})

describe('validateUpload', () => {
  const file = (size: number) => new File([new Uint8Array(size)], 'x.pdf')

  it('needs a type and a file', () => {
    expect(validateUpload('', file(10))).toBe('typeRequired')
    expect(validateUpload('ID', null)).toBe('fileRequired')
  })

  it('rejects empty files and files over 5 MB', () => {
    expect(validateUpload('ID', file(0))).toBe('empty')
    expect(validateUpload('ID', file(5 * 1024 * 1024 + 1))).toBe('tooLarge')
    expect(validateUpload('ID', file(5 * 1024 * 1024))).toBeNull()
  })
})
