import { screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { beforeEach, describe, expect, it } from 'vitest'
import { renderApp } from '../test/test-utils'

describe('SiteHeader', () => {
  beforeEach(() => {
    window.localStorage.clear()
    document.documentElement.style.overflow = ''
  })

  it('opens the full-screen menu and closes it again', async () => {
    const user = userEvent.setup()
    renderApp(['/'])

    const toggle = await screen.findByRole('button', { name: 'القائمة' })
    expect(toggle).toHaveAttribute('aria-expanded', 'false')

    await user.click(toggle)

    expect(screen.getByRole('button', { name: 'إغلاق' })).toHaveAttribute('aria-expanded', 'true')
    const menu = screen.getByRole('navigation', { name: 'قائمة الموقع' })
    expect(within(menu).getByRole('link', { name: /الرئيسية/ })).toBeInTheDocument()
    expect(within(menu).getByRole('link', { name: /المدير/ })).toBeInTheDocument()
    expect(document.documentElement.style.overflow).toBe('hidden')

    await user.keyboard('{Escape}')

    expect(screen.getByRole('button', { name: 'القائمة' })).toHaveAttribute('aria-expanded', 'false')
    expect(document.documentElement.style.overflow).toBe('')
  })

  it('closes the menu after choosing a link', async () => {
    const user = userEvent.setup()
    renderApp(['/'])

    await user.click(await screen.findByRole('button', { name: 'القائمة' }))
    const menu = screen.getByRole('navigation', { name: 'قائمة الموقع' })
    await user.click(within(menu).getByRole('link', { name: /المدير/ }))

    expect(await screen.findByRole('heading', { name: /manager area/i })).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'القائمة' })).toHaveAttribute('aria-expanded', 'false')
  })

  it('shows the menu in English after switching language', async () => {
    const user = userEvent.setup()
    renderApp(['/'])

    await user.click(await screen.findByRole('button', { name: 'التبديل إلى الإنجليزية' }))

    expect(screen.getByRole('button', { name: 'Menu' })).toBeInTheDocument()
  })
})
