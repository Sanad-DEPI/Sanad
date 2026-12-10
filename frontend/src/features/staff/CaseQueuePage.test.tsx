import { render, screen, within } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { setLanguage } from '../../app/i18n/languageStore'
import { LanguageProvider } from '../../i18n/LanguageProvider'
import * as service from '../../services/staffService'
import type { CaseItem } from '../../types/beneficiary'
import { CaseQueuePage } from './CaseQueuePage'

const caseItem = (id: string, status: string, fieldAssessmentApproved?: boolean): CaseItem => ({
  id,
  status,
  createdAtUtc: null,
  submittedAtUtc: null,
  statusNote: null,
  fieldAssessmentApproved,
})

describe('CaseQueuePage reviewer queue', () => {
  beforeEach(() => {
    vi.restoreAllMocks()
    setLanguage('en')
  })

  it('groups cases by field approval and keeps completed reviews visible', async () => {
    vi.spyOn(service, 'listStaffCases').mockResolvedValue([
      caseItem('waiting-field', 'PendingReview', false),
      caseItem('ready-review', 'PendingReview', true),
      caseItem('unknown-readiness', 'PendingReview'),
      caseItem('review-complete', 'Verified', true),
    ])

    render(
      <MemoryRouter>
        <LanguageProvider>
          <CaseQueuePage basePath="/reviewer/cases" variant="reviewer" />
        </LanguageProvider>
      </MemoryRouter>,
    )

    const awaitingField = await screen.findByRole('region', { name: 'Waiting for field assessment approval' })
    const ready = screen.getByRole('region', { name: 'Ready for document review' })
    const completed = screen.getByRole('region', { name: 'Document verification complete' })

    expect(within(awaitingField).getAllByRole('link', { name: 'Open' }).map((link) => link.getAttribute('href'))).toEqual([
      '/reviewer/cases/waiting-field',
      '/reviewer/cases/unknown-readiness',
    ])
    expect(within(ready).getByRole('link', { name: 'Open' })).toHaveAttribute('href', '/reviewer/cases/ready-review')
    expect(within(completed).getByRole('link', { name: 'Open' })).toHaveAttribute('href', '/reviewer/cases/review-complete')
  })
})
