import { screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { beforeEach, describe, expect, it } from 'vitest'
import { setLanguage } from '../app/i18n/languageStore'
import { renderApp } from '../test/test-utils'

describe('HomePage SiteHeader', () => {
  beforeEach(() => {
    window.localStorage.clear()
    setLanguage('ar')
  })

  it('opens the mobile menu and closes it after choosing a section', async () => {
    const user = userEvent.setup()
    renderApp(['/'])

    const toggle = await screen.findByRole('button', { name: 'القائمة' })
    const menu = document.getElementById('mobile-menu')!

    expect(toggle).toHaveAttribute('aria-expanded', 'false')
    expect(menu).toHaveAttribute('hidden')

    await user.click(toggle)

    expect(toggle).toHaveAttribute('aria-expanded', 'true')
    expect(menu).not.toHaveAttribute('hidden')
    await user.click(within(menu).getByRole('link', { name: 'الحملات' }))

    expect(toggle).toHaveAttribute('aria-expanded', 'false')
    expect(menu).toHaveAttribute('hidden')
  })

  it('switches the header to English', async () => {
    const user = userEvent.setup()
    renderApp(['/'])

    await user.click(await screen.findByRole('button', { name: 'التبديل إلى اللغة الإنجليزية' }))

    expect(screen.getByRole('button', { name: 'Menu' })).toBeInTheDocument()
  })
})
