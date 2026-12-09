import { render, screen } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { setLanguage } from '../../app/i18n/languageStore'
import { LanguageProvider } from '../../i18n/LanguageProvider'
import * as service from '../../services/beneficiaryService'
import { CasesPage } from './CasesPage'

const item = (id: string, status: string) => ({ id, status, createdAtUtc: '2026-12-01T10:00:00Z', submittedAtUtc: null, statusNote: null })

function renderPage() {
  return render(
    <MemoryRouter>
      <LanguageProvider>
        <CasesPage />
      </LanguageProvider>
    </MemoryRouter>,
  )
}

describe('CasesPage', () => {
  beforeEach(() => {
    vi.restoreAllMocks()
    setLanguage('en')
  })

  it('offers a new case when the family has none', async () => {
    vi.spyOn(service, 'listMyCases').mockResolvedValue([])
    renderPage()
    expect(await screen.findByRole('link', { name: 'Start a new case' })).toBeInTheDocument()
  })

  it('hides the new-case action while a case is active and explains why', async () => {
    vi.spyOn(service, 'listMyCases').mockResolvedValue([item('c1', 'PendingReview')])
    renderPage()
    expect(await screen.findByText(/only one active case/)).toBeInTheDocument()
    expect(screen.queryByRole('link', { name: 'Start a new case' })).not.toBeInTheDocument()
  })

  it('allows a new case after the previous one was withdrawn', async () => {
    vi.spyOn(service, 'listMyCases').mockResolvedValue([item('c1', 'Withdrawn')])
    renderPage()
    expect(await screen.findByRole('link', { name: 'Start a new case' })).toBeInTheDocument()
  })
})
