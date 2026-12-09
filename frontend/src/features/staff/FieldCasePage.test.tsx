import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter, Route, Routes } from 'react-router-dom'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { setLanguage } from '../../app/i18n/languageStore'
import { LanguageProvider } from '../../i18n/LanguageProvider'
import { emptySurvey } from '../../lib/survey'
import * as service from '../../services/staffService'
import type { CaseDetail } from '../../types/beneficiary'
import { FieldCasePage } from './FieldCasePage'
import { FieldNeedsPage } from './FieldNeedsPage'

const detail: CaseDetail = {
  id: 'c1',
  status: 'PendingReview',
  createdAtUtc: null,
  submittedAtUtc: '2026-12-02T10:00:00Z',
  statusNote: null,
  survey: { ...emptySurvey(), familySize: '4' },
  history: [],
  approvals: [],
}

function renderCase(item: CaseDetail) {
  vi.spyOn(service, 'getStaffCase').mockResolvedValue(item)
  return render(
    <MemoryRouter initialEntries={['/field-officer/cases/c1']}>
      <LanguageProvider>
        <Routes>
          <Route path="field-officer/cases/:caseId" element={<FieldCasePage />} />
        </Routes>
      </LanguageProvider>
    </MemoryRouter>,
  )
}

describe('FieldCasePage', () => {
  beforeEach(() => {
    vi.restoreAllMocks()
    setLanguage('en')
  })

  it('lets the officer update the survey and record the assessment before approval', async () => {
    renderCase(detail)
    expect(await screen.findByRole('button', { name: 'Save survey updates' })).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Approve step' })).toBeInTheDocument()
  })

  it('makes the survey read-only once the field assessment is approved', async () => {
    renderCase({ ...detail, approvals: [{ step: 'FieldAssessment', decision: 'Approved', comment: null, atUtc: null }] })
    expect(await screen.findByText('The survey is read-only now.')).toBeInTheDocument()
    expect(screen.queryByRole('button', { name: 'Save survey updates' })).not.toBeInTheDocument()
    expect(screen.queryByRole('button', { name: 'Approve step' })).not.toBeInTheDocument()
  })

  it('links to the specific needs of the case', async () => {
    renderCase(detail)
    expect(await screen.findByRole('link', { name: 'Specific needs' })).toHaveAttribute('href', '/field-officer/cases/c1/needs')
  })
})

describe('FieldNeedsPage', () => {
  beforeEach(() => {
    vi.restoreAllMocks()
    setLanguage('en')
  })

  function renderNeeds() {
    return render(
      <MemoryRouter initialEntries={['/field-officer/cases/c1/needs']}>
        <LanguageProvider>
          <Routes>
            <Route path="field-officer/cases/:caseId/needs" element={<FieldNeedsPage />} />
          </Routes>
        </LanguageProvider>
      </MemoryRouter>,
    )
  }

  it('lists needs with funding as read-only text, and validates before adding', async () => {
    vi.spyOn(service, 'listOfficerNeeds').mockResolvedValue([
      { id: 'n1', description: 'Wheelchair', category: 'Medical', estimatedPrice: 4500, fundedAmount: 1000, status: 'PartiallyFunded' },
    ])
    const create = vi.spyOn(service, 'createNeed')
    renderNeeds()
    expect(await screen.findByText('Wheelchair')).toBeInTheDocument()
    expect(screen.getByText('PartiallyFunded')).toBeInTheDocument()
    await userEvent.click(screen.getByRole('button', { name: 'Add need' }))
    expect(screen.getAllByText('This field is required.')).toHaveLength(3)
    expect(create).not.toHaveBeenCalled()
  })
})
