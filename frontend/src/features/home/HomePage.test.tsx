import { screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { beforeEach, describe, expect, it } from 'vitest'
import { setLanguage } from '../../app/i18n/languageStore'
import { renderApp } from '../../test/test-utils'

describe('HomePage', () => {
  beforeEach(() => {
    window.localStorage.clear()
    setLanguage('ar')
  })

  it('opens in Arabic with right-to-left direction and Arabic digits', async () => {
    const { container } = renderApp(['/'])

    expect(await screen.findByRole('heading', { level: 1, name: 'نصنع حياةً أفضل، بكم.' })).toBeInTheDocument()
    expect(container.querySelector('.site')).toHaveAttribute('dir', 'rtl')
    expect(screen.getByText(/٣٬٢١٠/)).toBeInTheDocument()
  })

  it('switches every text and number to English', async () => {
    const user = userEvent.setup()
    const { container } = renderApp(['/'])

    await user.click(await screen.findByRole('button', { name: 'التبديل إلى اللغة الإنجليزية' }))

    expect(screen.getByRole('heading', { level: 1, name: 'Making life better, through you.' })).toBeInTheDocument()
    expect(container.querySelector('.site')).toHaveAttribute('dir', 'ltr')
    expect(document.documentElement.lang).toBe('en')
    expect(screen.getByText(/3,210/)).toBeInTheDocument()
    expect(screen.queryByText(/٣٬٢١٠/)).not.toBeInTheDocument()
    expect(screen.getByText('EGP 4,150,000')).toBeInTheDocument()
  })

  it('validates a custom donation amount', async () => {
    const user = userEvent.setup()
    renderApp(['/'])
    const form = (await screen.findByRole('heading', { name: 'ساهم بما تستطيع' })).closest('form')!

    await user.type(within(form).getByRole('textbox'), '0')
    await user.click(within(form).getByRole('button', { name: /تبرّع بمبلغ/ }))

    expect(within(form).getByRole('alert')).toHaveTextContent('من فضلك اكتب مبلغاً صحيحاً')
  })
})
