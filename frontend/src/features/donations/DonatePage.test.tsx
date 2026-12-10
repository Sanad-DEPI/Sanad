import { render, screen } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { setLanguage } from '../../app/i18n/languageStore'
import { LanguageProvider } from '../../i18n/LanguageProvider'
import * as donationService from '../../services/donationService'
import { DonatePage } from './DonatePage'

function renderPage(path = '/donate') {
  return render(
    <MemoryRouter initialEntries={[path]}>
      <LanguageProvider>
        <DonatePage />
      </LanguageProvider>
    </MemoryRouter>,
  )
}

describe('DonatePage', () => {
  beforeEach(() => {
    window.localStorage.clear()
    setLanguage('en')
    vi.restoreAllMocks()
  })

  it('preselects the general fund when arriving from a campaign', async () => {
    vi.spyOn(donationService, 'listCategories').mockResolvedValue([
      { id: 'health-id', name: { ar: null, en: null, plain: 'Health' } },
      { id: 'general-id', name: { ar: null, en: null, plain: 'General' } },
      { id: 'education-id', name: { ar: null, en: null, plain: 'Education' } },
    ])

    renderPage('/donate?campaign=aswan-health')

    expect(await screen.findByLabelText('Donation category')).toHaveValue('general-id')
  })

  it('shows Arabic category names in the dropdown', async () => {
    setLanguage('ar')
    vi.spyOn(donationService, 'listCategories').mockResolvedValue([
      { id: 'food-id', name: { ar: null, en: null, plain: 'Food' } },
      { id: 'clothing-id', name: { ar: null, en: null, plain: 'Clothing' } },
    ])

    renderPage()

    const select = await screen.findByLabelText('مجال التبرع')
    expect(select).toHaveValue('')
    expect(screen.getByRole('option', { name: 'غذاء' })).toHaveValue('food-id')
    expect(screen.getByRole('option', { name: 'ملابس' })).toHaveValue('clothing-id')
  })
})
