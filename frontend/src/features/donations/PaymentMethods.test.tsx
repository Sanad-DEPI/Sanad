import { render, screen, within } from '@testing-library/react'
import { beforeEach, describe, expect, it } from 'vitest'
import { setLanguage } from '../../app/i18n/languageStore'
import { LanguageProvider } from '../../i18n/LanguageProvider'
import { PaymentMethods } from './PaymentMethods'

describe('PaymentMethods', () => {
  beforeEach(() => {
    window.localStorage.clear()
    setLanguage('en')
  })

  it('keeps the bank card selected and labels unavailable methods as coming soon', () => {
    render(
      <LanguageProvider>
        <PaymentMethods />
      </LanguageProvider>,
    )

    expect(screen.getByRole('radio', { name: 'Bank card' })).toBeChecked()
    expect(screen.getByRole('radio', { name: 'Paymob' })).not.toBeChecked()

    const fawry = screen.getByText('Fawry').closest('label')!
    expect(within(fawry).getByText('Coming soon')).toBeInTheDocument()
  })
})
