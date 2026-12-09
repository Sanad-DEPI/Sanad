import { render, screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter, Route, Routes } from 'react-router-dom'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { setLanguage } from '../../app/i18n/languageStore'
import { LanguageProvider } from '../../i18n/LanguageProvider'
import * as manager from '../../services/managerService'
import * as staff from '../../services/staffService'
import { ManagerFamilyPage } from './ManagerFamilyPage'

function renderPage(raw: unknown) {
  vi.spyOn(staff, 'getFamilyRaw').mockResolvedValue(raw)
  return render(
    <MemoryRouter initialEntries={['/manager/families/f1']}>
      <LanguageProvider>
        <Routes>
          <Route path="manager/families/:familyId" element={<ManagerFamilyPage />} />
        </Routes>
      </LanguageProvider>
    </MemoryRouter>,
  )
}

const active = { id: 'f1', headFullName: 'Mona Ali', nationalId: '29801010101010', isActive: true, members: [{ fullName: 'Sara Ali', relationship: 'Daughter' }] }

describe('ManagerFamilyPage', () => {
  beforeEach(() => {
    vi.restoreAllMocks()
    setLanguage('en')
  })

  it('shows the identity fields the API returns to the Manager', async () => {
    renderPage(active)
    expect(await screen.findByText('Mona Ali')).toBeInTheDocument()
    expect(screen.getByText('29801010101010')).toBeInTheDocument()
    expect(screen.getByText('Sara Ali')).toBeInTheDocument()
    expect(within(screen.getByRole('region', { name: 'Family status' })).getByText('Active')).toBeInTheDocument()
  })

  it('requires a reason to deactivate, then sends it once', async () => {
    const deactivate = vi.spyOn(manager, 'deactivateFamily').mockResolvedValue({})
    renderPage(active)
    await userEvent.click(await screen.findByRole('button', { name: 'Deactivate family' }))
    await userEvent.click(screen.getByRole('button', { name: 'Deactivate family' }))
    expect(screen.getByText('Write a comment first.')).toBeInTheDocument()
    expect(deactivate).not.toHaveBeenCalled()
    await userEvent.type(screen.getByLabelText('Reason for deactivating'), 'Moved abroad')
    await userEvent.click(screen.getByRole('button', { name: 'Deactivate family' }))
    expect(deactivate).toHaveBeenCalledTimes(1)
    expect(deactivate).toHaveBeenCalledWith('f1', 'Moved abroad')
    expect(await screen.findByText('Family deactivated.')).toBeInTheDocument()
  })

  it('offers only reactivation for a deactivated family', async () => {
    const reactivate = vi.spyOn(manager, 'reactivateFamily').mockResolvedValue({})
    renderPage({ ...active, isActive: false })
    expect(within(await screen.findByRole('region', { name: 'Family status' })).getByText('Deactivated')).toBeInTheDocument()
    expect(screen.queryByRole('button', { name: 'Deactivate family' })).not.toBeInTheDocument()
    await userEvent.click(screen.getByRole('button', { name: 'Reactivate family' }))
    await userEvent.click(screen.getByRole('button', { name: 'Reactivate family' }))
    expect(reactivate).toHaveBeenCalledWith('f1')
  })

  it('shows the server message when deactivating fails', async () => {
    vi.spyOn(manager, 'deactivateFamily').mockRejectedValue(new Error('Family has an active case.'))
    renderPage(active)
    await userEvent.click(await screen.findByRole('button', { name: 'Deactivate family' }))
    await userEvent.type(screen.getByLabelText('Reason for deactivating'), 'Test')
    await userEvent.click(screen.getByRole('button', { name: 'Deactivate family' }))
    expect(await screen.findByText('Family has an active case.')).toBeInTheDocument()
  })
})
