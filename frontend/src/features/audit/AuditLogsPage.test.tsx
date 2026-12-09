import { render, screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter } from 'react-router-dom'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { setLanguage } from '../../app/i18n/languageStore'
import { LanguageProvider } from '../../i18n/LanguageProvider'
import { auditPageSize } from '../../lib/auditFilters'
import * as service from '../../services/auditService'
import type { AuditEntry } from '../../types/audit'
import { AuditLogsPage } from './AuditLogsPage'

const entry = (over: Partial<AuditEntry> = {}): AuditEntry => ({
  id: 'a1', occurredAtUtc: '2026-12-09T10:00:00Z', action: 'PayoutAuthorized', entityName: 'Payout', entityId: 'p-123',
  actor: 'manager@sanad.test', details: '{"amount":1200}', extra: [], ...over,
})

function renderPage() {
  return render(
    <MemoryRouter>
      <LanguageProvider>
        <AuditLogsPage />
      </LanguageProvider>
    </MemoryRouter>,
  )
}

beforeEach(() => {
  vi.restoreAllMocks()
  setLanguage('en')
})

describe('AuditLogsPage', () => {
  it('loads the first page with take and skip only', async () => {
    const list = vi.spyOn(service, 'listAuditLogs').mockResolvedValue([entry()])
    renderPage()
    expect(await screen.findByText('PayoutAuthorized')).toBeInTheDocument()
    expect(list).toHaveBeenCalledWith({ take: auditPageSize, skip: 0 })
    expect(screen.getByText('manager@sanad.test')).toBeInTheDocument()
    expect(screen.getByText('p-123')).toBeInTheDocument()
  })

  it('shows the details field exactly as returned', async () => {
    vi.spyOn(service, 'listAuditLogs').mockResolvedValue([entry({ details: '{"amount":1200}' })])
    renderPage()
    expect(await screen.findByText('{"amount":1200}')).toBeInTheDocument()
  })

  it('shows a dash instead of inventing a value when a field is missing', async () => {
    vi.spyOn(service, 'listAuditLogs').mockResolvedValue([entry({ actor: null, details: null, entityId: null })])
    renderPage()
    await screen.findByText('PayoutAuthorized')
    const row = screen.getAllByRole('row')[1]
    expect(within(row).getAllByText('—')).toHaveLength(3)
  })

  it('is read-only: no edit, delete or save controls', async () => {
    vi.spyOn(service, 'listAuditLogs').mockResolvedValue([entry()])
    renderPage()
    await screen.findByText('PayoutAuthorized')
    expect(screen.queryByRole('button', { name: /edit|delete|remove|save/i })).not.toBeInTheDocument()
  })

  it('sends the filters, with whole UTC days, and returns to page 1', async () => {
    const list = vi.spyOn(service, 'listAuditLogs').mockResolvedValue([entry()])
    renderPage()
    await screen.findByText('PayoutAuthorized')
    await userEvent.type(screen.getByLabelText('Entity'), 'Payout')
    await userEvent.type(screen.getByLabelText('Entity ID'), 'p-123')
    await userEvent.type(screen.getByLabelText('Action', { selector: '#audit-action' }), 'Authorize')
    await userEvent.type(screen.getByLabelText('From date'), '2026-12-01')
    await userEvent.type(screen.getByLabelText(/To date/), '2026-12-09')
    await userEvent.click(screen.getByRole('button', { name: 'Apply filters' }))
    await waitFor(() =>
      expect(list).toHaveBeenLastCalledWith({
        entityName: 'Payout', entityId: 'p-123', action: 'Authorize',
        fromUtc: '2026-12-01T00:00:00Z', toUtc: '2026-12-09T23:59:59.999Z', take: auditPageSize, skip: 0,
      }),
    )
  })

  it('does not search on every keystroke, only when applied', async () => {
    const list = vi.spyOn(service, 'listAuditLogs').mockResolvedValue([])
    renderPage()
    await screen.findByText('There are no audit entries yet.')
    await userEvent.type(screen.getByLabelText('Entity'), 'Pay')
    expect(list).toHaveBeenCalledTimes(1)
  })

  it('blocks an end date before the start date', async () => {
    const list = vi.spyOn(service, 'listAuditLogs').mockResolvedValue([])
    renderPage()
    await screen.findByText('There are no audit entries yet.')
    await userEvent.type(screen.getByLabelText('From date'), '2026-12-09')
    await userEvent.type(screen.getByLabelText(/To date/), '2026-12-01')
    expect(screen.getByText('The end date must not be before the start date.')).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Apply filters' })).toBeDisabled()
    expect(list).toHaveBeenCalledTimes(1)
  })

  it('clears the filters and reloads', async () => {
    const list = vi.spyOn(service, 'listAuditLogs').mockResolvedValue([entry()])
    renderPage()
    await screen.findByText('PayoutAuthorized')
    await userEvent.type(screen.getByLabelText('Entity'), 'Payout')
    await userEvent.click(screen.getByRole('button', { name: 'Apply filters' }))
    await waitFor(() => expect(list).toHaveBeenLastCalledWith(expect.objectContaining({ entityName: 'Payout' })))
    await userEvent.click(screen.getByRole('button', { name: 'Clear filters' }))
    await waitFor(() => expect(list).toHaveBeenLastCalledWith({ take: auditPageSize, skip: 0 }))
    expect(screen.getByLabelText('Entity')).toHaveValue('')
  })

  it('pages with skip when a full page comes back', async () => {
    const full = Array.from({ length: auditPageSize }, (_, index) => entry({ id: `a${index}`, action: `Act${index}` }))
    const list = vi.spyOn(service, 'listAuditLogs').mockResolvedValue(full)
    renderPage()
    await screen.findByText('Act0')
    await userEvent.click(screen.getByRole('button', { name: 'Next' }))
    await waitFor(() => expect(list).toHaveBeenLastCalledWith({ take: auditPageSize, skip: auditPageSize }))
  })

  it('tells filtered from unfiltered emptiness', async () => {
    vi.spyOn(service, 'listAuditLogs').mockResolvedValueOnce([]).mockResolvedValueOnce([])
    renderPage()
    expect(await screen.findByText('There are no audit entries yet.')).toBeInTheDocument()
    await userEvent.type(screen.getByLabelText('Entity'), 'Nothing')
    await userEvent.click(screen.getByRole('button', { name: 'Apply filters' }))
    expect(await screen.findByText('No audit entries match these filters.')).toBeInTheDocument()
  })

  it('shows an error with retry', async () => {
    const list = vi.spyOn(service, 'listAuditLogs').mockRejectedValueOnce(new Error('Forbidden')).mockResolvedValueOnce([entry()])
    renderPage()
    expect(await screen.findByText('Forbidden')).toBeInTheDocument()
    await userEvent.click(screen.getByRole('button', { name: 'Try again' }))
    expect(await screen.findByText('PayoutAuthorized')).toBeInTheDocument()
    expect(list).toHaveBeenCalledTimes(2)
  })
})
