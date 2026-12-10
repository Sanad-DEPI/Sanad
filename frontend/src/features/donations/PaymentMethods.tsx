import { useState } from 'react'
import { Alert } from '../../components/Alert'
import { useTranslation } from '../../i18n/languageContext'

/**
 * Payment method picker shared by the guest and the donor donation forms.
 * The card method is the only one open; the others show a note only after a click.
 */
export function PaymentMethods() {
  const { t } = useTranslation()
  const [soonMethod, setSoonMethod] = useState<string | null>(null)

  return (
    <>
      <fieldset className="payment-methods">
        <legend>{t('donation.paymentMethods.title')}</legend>
        <div className="payment-methods__grid">
          <button
            type="button"
            className="payment-method payment-method--selected"
            aria-pressed="true"
            title={t('donation.paymentMethods.cardHint')}
            onClick={() => setSoonMethod(null)}
          >
            <span className="payment-method__logo payment-method__logo--card" aria-hidden="true">
              <svg viewBox="0 0 24 24" width="20" height="20" fill="none" stroke="currentColor" strokeWidth="1.8">
                <rect x="2" y="5" width="20" height="14" rx="2.5" />
                <path d="M2 10h20" />
              </svg>
            </span>
            <span className="payment-method__name">{t('donation.paymentMethods.card')}</span>
          </button>
          {([
            ['fawry', t('donation.paymentMethods.fawry'), 'fawry'],
            ['wallet', t('donation.paymentMethods.wallet'), null],
            ['instapay', t('donation.paymentMethods.instapay'), 'instaPay'],
            ['applePay', t('donation.paymentMethods.applePay'), ' Pay'],
          ] as const).map(([id, label, wordmark]) => (
            <button
              key={id}
              type="button"
              className="payment-method"
              aria-pressed={soonMethod === id}
              onClick={() => setSoonMethod((current) => (current === id ? null : id))}
            >
              <span className={`payment-method__logo payment-method__logo--${id}`} aria-hidden="true">
                {wordmark ?? (
                  <svg viewBox="0 0 24 24" width="20" height="20" fill="none" stroke="currentColor" strokeWidth="1.8">
                    <rect x="6" y="2.5" width="12" height="19" rx="2.5" />
                    <path d="M11 19h2" />
                  </svg>
                )}
              </span>
              <span className="payment-method__name">{label}</span>
              {soonMethod === id && (
                <span className="payment-method__badge">{t('donation.paymentMethods.comingSoon')}</span>
              )}
            </button>
          ))}
        </div>
      </fieldset>
      {soonMethod && <Alert variant="info">{t('donation.paymentMethods.comingSoonNote')}</Alert>}
    </>
  )
}
