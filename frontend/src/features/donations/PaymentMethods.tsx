import { useEffect, useRef, useState } from 'react'
import { Alert } from '../../components/Alert'
import { useTranslation } from '../../i18n/languageContext'

interface PaymentMethodsProps {
  onSelectionChange?: (method: string, available: boolean) => void
}

const AVAILABLE_METHODS = new Set(['card', 'paymob'])

/**
 * Payment method picker shared by the guest and the donor donation forms.
 * Rendered as a radio group: only the available methods can be paid with.
 */
export function PaymentMethods({ onSelectionChange }: PaymentMethodsProps) {
  const { t } = useTranslation()
  const [selected, setSelected] = useState('card')
  const didInit = useRef(false)

  useEffect(() => {
    if (!didInit.current) {
      didInit.current = true
      onSelectionChange?.('card', true)
    }
  }, [onSelectionChange])

  const methods: ReadonlyArray<{ id: string; label: string; wordmark: React.ReactNode }> = [
    {
      id: 'card',
      label: t('donation.paymentMethods.card'),
      wordmark: (
        <svg viewBox="0 0 24 24" width="20" height="20" fill="none" stroke="currentColor" strokeWidth="1.8" aria-hidden="true">
          <rect x="2" y="5" width="20" height="14" rx="2.5" />
          <path d="M2 10h20" />
        </svg>
      ),
    },
    {
      id: 'paymob',
      label: 'Paymob',
      wordmark: <img src="/brand/paymob-logo.png" alt="Paymob" className="payment-method__img" />,
    },
    { id: 'fawry', label: t('donation.paymentMethods.fawry'), wordmark: <img src="/brand/fawry-logo.png" alt="Fawry" className="payment-method__img" /> },
    {
      id: 'wallet',
      label: t('donation.paymentMethods.wallet'),
      wordmark: (
        <svg viewBox="0 0 24 24" width="20" height="20" fill="none" stroke="currentColor" strokeWidth="1.8" aria-hidden="true">
          <rect x="6" y="2.5" width="12" height="19" rx="2.5" />
          <path d="M11 19h2" />
        </svg>
      ),
    },
    { id: 'instapay', label: t('donation.paymentMethods.instapay'), wordmark: <img src="/brand/instapay-logo.png" alt="InstaPay" className="payment-method__img" /> },
    {
      id: 'applePay',
      label: t('donation.paymentMethods.applePay'),
      wordmark: (
        <span className="payment-method__apple">
          <svg viewBox="0 0 24 24" width="14" height="14" fill="currentColor" aria-hidden="true">
            <path d="M18.71 19.5c-.83 1.24-1.71 2.45-3.05 2.47-1.34.03-1.77-.79-3.29-.79-1.53 0-2 .77-3.27.82-1.31.05-2.3-1.32-3.14-2.53C4.25 17 2.94 12.45 4.7 9.39c.87-1.52 2.43-2.48 4.12-2.51 1.28-.02 2.5.87 3.29.87.78 0 2.26-1.07 3.81-.91.65.03 2.47.26 3.64 1.98-.09.06-2.17 1.28-2.15 3.81.03 3.02 2.65 4.03 2.68 4.04-.03.07-.42 1.44-1.38 2.83M13 3.5c.73-.83 1.94-1.46 2.94-1.5.13 1.17-.34 2.35-1.04 3.19-.69.85-1.83 1.51-2.95 1.42-.15-1.15.41-2.35 1.05-3.11z" />
          </svg>{' '}Pay
        </span>
      ),
    },
  ]

  const available = AVAILABLE_METHODS.has(selected)

  function choose(id: string) {
    setSelected(id)
    onSelectionChange?.(id, AVAILABLE_METHODS.has(id))
  }

  return (
    <>
      <fieldset className="payment-methods">
        <legend>{t('donation.paymentMethods.title')}</legend>
        <div className="payment-methods__grid" role="radiogroup">
          {methods.map(({ id, label, wordmark }) => {
            const isAvailable = AVAILABLE_METHODS.has(id)
            const isSelected = selected === id
            return (
              <label
                key={id}
                className={`payment-method${isSelected ? ' payment-method--selected' : ''}${!isAvailable ? ' payment-method--soon' : ''}`}
              >
                <input
                  type="radio"
                  name="paymentMethod"
                  value={id}
                  checked={isSelected}
                  onChange={() => choose(id)}
                  className="payment-method__radio"
                />
                <span className={`payment-method__logo payment-method__logo--${id}`} title={id === 'card' ? t('donation.paymentMethods.cardHint') : undefined} aria-hidden="true">
                  {wordmark}
                </span>
                <span className="payment-method__name">{label}</span>
                {isAvailable ? (
                  <span className="payment-method__badge payment-method__badge--placeholder" aria-hidden="true">{'\u00A0'}</span>
                ) : (
                  <span className="payment-method__badge">{t('donation.paymentMethods.comingSoon')}</span>
                )}
              </label>
            )
          })}
        </div>
      </fieldset>
      {!available && <Alert variant="info">{t('donation.paymentMethods.comingSoonNote')}</Alert>}
    </>
  )
}
