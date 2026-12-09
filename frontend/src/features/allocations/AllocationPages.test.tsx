import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter, Route, Routes } from 'react-router-dom'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { setLanguage } from '../../app/i18n/languageStore'
import { LanguageProvider } from '../../i18n/LanguageProvider'
import * as allocation from '../../services/allocationService'
import * as staff from '../../services/staffService'
import type { OfficerNeed } from '../../types/staff'
import { AllocationsPage } from './AllocationsPage'
import { ManagerNeedsPage } from './ManagerNeedsPage'

const caseId = '3fa85f64-5717-4562-b3fc-2c963f66afa6'

function renderAt(path: string) {
  return render(
    <MemoryRouter initialEntries={[path]}>
      <LanguageProvider>
        <Routes>
          <Route path="manager/allocations" element={<AllocationsPage />} />
          <Route path="manager/needs" element={<ManagerNeedsPage />} />
        </Routes>
      </LanguageProvider>
    </MemoryRouter>,
  )
}

describe('AllocationsPage', () => {
  beforeEach(() => {
    vi.restoreAllMocks()
    setLanguage('en')
    vi.spyOn(allocation, 'listAllocations').mockResolvedValue([{ caseId, amount: 300, status: 'Allocated' }])
  })

  it('browses allocations as returned', async () => {
    renderAt('/manager/allocations')
    expect(await screen.findByText('300 EGP')).toBeInTheDocument()
    expect(screen.getByRole('columnheader', { name: 'Amount' })).toBeInTheDocument()
  })

  it('asks for confirmation before running, runs once, and shows what the server returned', async () => {
    const run = vi.spyOn(allocation, 'runAllocations').mockResolvedValue({ allocatedCount: 3, totalAllocated: 900 })
    renderAt('/manager/allocations')
    await userEvent.click(await screen.findByRole('button', { name: 'Run allocation' }))
    expect(run).not.toHaveBeenCalled()
    await userEvent.click(screen.getByRole('button', { name: 'Run allocation' }))
    expect(run).toHaveBeenCalledTimes(1)
    expect(await screen.findByText('The allocation run finished. The server returned:')).toBeInTheDocument()
    expect(screen.getByText('900 EGP')).toBeInTheDocument()
  })

  it('shows the server message when the run fails', async () => {
    vi.spyOn(allocation, 'runAllocations').mockRejectedValue(new Error('No active scoring rule set.'))
    renderAt('/manager/allocations')
    await userEvent.click(await screen.findByRole('button', { name: 'Run allocation' }))
    await userEvent.click(screen.getByRole('button', { name: 'Run allocation' }))
    expect(await screen.findByText('No active scoring rule set.')).toBeInTheDocument()
  })

  it('refuses an invalid case id for the release and for the filter', async () => {
    const release = vi.spyOn(allocation, 'releaseCaseAllocations').mockResolvedValue(1)
    renderAt('/manager/allocations')
    await screen.findByText('300 EGP')
    await userEvent.type(document.getElementById('release-case') as HTMLInputElement, 'not-a-guid')
    await userEvent.click(screen.getByRole('button', { name: 'Release allocations' }))
    expect(screen.getByText('Enter a valid case ID (a GUID).')).toBeInTheDocument()
    expect(release).not.toHaveBeenCalled()
    await userEvent.type(document.getElementById('allocation-case') as HTMLInputElement, 'xyz')
    await userEvent.click(screen.getByRole('button', { name: 'Filter' }))
    expect(screen.getAllByText('Enter a valid case ID (a GUID).')).toHaveLength(2)
  })

  it('releases a case after confirmation and reports the count', async () => {
    const release = vi.spyOn(allocation, 'releaseCaseAllocations').mockResolvedValue(2)
    renderAt('/manager/allocations')
    await screen.findByText('300 EGP')
    await userEvent.type(document.getElementById('release-case') as HTMLInputElement, caseId)
    await userEvent.click(screen.getByRole('button', { name: 'Release allocations' }))
    expect(release).not.toHaveBeenCalled()
    await userEvent.click(screen.getByRole('button', { name: 'Release' }))
    expect(release).toHaveBeenCalledTimes(1)
    expect(release).toHaveBeenCalledWith(caseId)
    expect(await screen.findByText('Release finished: 2 release record(s) written.')).toBeInTheDocument()
  })

  it('says so when nothing remained to release', async () => {
    vi.spyOn(allocation, 'releaseCaseAllocations').mockResolvedValue(0)
    renderAt('/manager/allocations')
    await screen.findByText('300 EGP')
    await userEvent.type(document.getElementById('release-case') as HTMLInputElement, caseId)
    await userEvent.click(screen.getByRole('button', { name: 'Release allocations' }))
    await userEvent.click(screen.getByRole('button', { name: 'Release' }))
    expect(await screen.findByText('Nothing remained to release for this case.')).toBeInTheDocument()
  })
})

const funded: OfficerNeed = { id: 'n1', description: 'Fridge', category: 'Home', estimatedPrice: 5000, fundedAmount: 5000, status: 'Funded' }
const open: OfficerNeed = { id: 'n2', description: 'Wheelchair', category: 'Health', estimatedPrice: 8000, fundedAmount: 1000, status: 'PartiallyFunded' }
const started: OfficerNeed = { id: 'n3', description: 'Stove', category: 'Home', estimatedPrice: 3000, fundedAmount: 3000, status: 'PurchaseRequested' }

describe('ManagerNeedsPage', () => {
  beforeEach(() => {
    vi.restoreAllMocks()
    setLanguage('en')
  })

  it('asks for a case first', () => {
    renderAt('/manager/needs')
    expect(screen.getByText('Choose a case to see its needs.')).toBeInTheDocument()
  })

  it('refuses a case id that is not a GUID', async () => {
    const list = vi.spyOn(staff, 'listOfficerNeeds').mockResolvedValue([])
    renderAt('/manager/needs')
    await userEvent.type(screen.getByLabelText('Case ID'), 'abc')
    await userEvent.click(screen.getByRole('button', { name: 'Show needs' }))
    expect(screen.getByText('Enter a valid case ID (a GUID).')).toBeInTheDocument()
    expect(list).not.toHaveBeenCalled()
  })

  it('offers a purchase for a funded need only, and says why the others have none', async () => {
    vi.spyOn(staff, 'listOfficerNeeds').mockResolvedValue([funded, open, started])
    renderAt(`/manager/needs?caseId=${caseId}`)
    expect(await screen.findByText('Fridge')).toBeInTheDocument()
    expect(screen.getAllByRole('button', { name: 'Request purchase' })).toHaveLength(1)
    expect(screen.getByText('Not funded yet')).toBeInTheDocument()
    expect(screen.getByText('Purchase already started')).toBeInTheDocument()
  })

  it('confirms, requests once, and shows the purchase the server returned', async () => {
    vi.spyOn(staff, 'listOfficerNeeds').mockResolvedValue([funded])
    const request = vi.spyOn(allocation, 'requestNeedPurchase').mockResolvedValue({ id: 'p1', status: 'Requested' })
    renderAt(`/manager/needs?caseId=${caseId}`)
    await userEvent.click(await screen.findByRole('button', { name: 'Request purchase' }))
    expect(request).not.toHaveBeenCalled()
    expect(screen.getByText(/A purchase will be requested for: Fridge/)).toBeInTheDocument()
    await userEvent.click(screen.getAllByRole('button', { name: 'Request purchase' })[0])
    expect(request).toHaveBeenCalledTimes(1)
    expect(request).toHaveBeenCalledWith('n1')
    expect(await screen.findByText('Purchase requested. The server returned:')).toBeInTheDocument()
    expect(screen.getByText('Requested')).toBeInTheDocument()
  })

  it('shows the server message when the request is refused', async () => {
    vi.spyOn(staff, 'listOfficerNeeds').mockResolvedValue([funded])
    vi.spyOn(allocation, 'requestNeedPurchase').mockRejectedValue(new Error('The need is not funded.'))
    renderAt(`/manager/needs?caseId=${caseId}`)
    await userEvent.click(await screen.findByRole('button', { name: 'Request purchase' }))
    await userEvent.click(screen.getAllByRole('button', { name: 'Request purchase' })[0])
    expect(await screen.findByText('The need is not funded.')).toBeInTheDocument()
  })
})
