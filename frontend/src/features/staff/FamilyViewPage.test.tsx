import { render, screen } from '@testing-library/react'
import { MemoryRouter, Route, Routes } from 'react-router-dom'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { setLanguage } from '../../app/i18n/languageStore'
import { LanguageProvider } from '../../i18n/LanguageProvider'
import * as service from '../../services/staffService'
import { FamilyListPage } from './FamilyListPage'
import { FamilyViewPage } from './FamilyViewPage'

describe('staff family pages', () => {
  beforeEach(() => {
    vi.restoreAllMocks()
    setLanguage('en')
  })

  it('shows only the summary fields the API returns', async () => {
    vi.spyOn(service, 'listFamilySummaries').mockResolvedValue([{ id: 'f1-aaaa-bbbb', region: 'Giza', memberCount: 4 }])
    render(
      <MemoryRouter>
        <LanguageProvider>
          <FamilyListPage />
        </LanguageProvider>
      </MemoryRouter>,
    )
    expect(await screen.findByText('Giza')).toBeInTheDocument()
    expect(screen.getByRole('columnheader', { name: 'Region' })).toBeInTheDocument()
    expect(screen.getByRole('columnheader', { name: 'Number of members' })).toBeInTheDocument()
    expect(screen.queryByRole('columnheader', { name: 'Head of family' })).not.toBeInTheDocument()
    expect(screen.getByRole('link', { name: 'Open' })).toHaveAttribute('href', '/reviewer/families/f1-aaaa-bbbb')
  })

  it('does not invent identity fields on the details page', async () => {
    vi.spyOn(service, 'getFamilyRaw').mockResolvedValue({ id: 'f1', memberCount: 3, members: [{ relationship: 'Son' }] })
    render(
      <MemoryRouter initialEntries={['/reviewer/families/f1']}>
        <LanguageProvider>
          <Routes>
            <Route path="reviewer/families/:familyId" element={<FamilyViewPage />} />
          </Routes>
        </LanguageProvider>
      </MemoryRouter>,
    )
    expect(await screen.findByText('Number of members')).toBeInTheDocument()
    expect(screen.queryByText('Head of family')).not.toBeInTheDocument()
    expect(screen.queryByText('National ID')).not.toBeInTheDocument()
    expect(screen.getByText('Son')).toBeInTheDocument()
  })
})
