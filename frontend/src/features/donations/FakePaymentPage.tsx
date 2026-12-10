import { useState } from 'react'
import { useNavigate, useParams } from 'react-router-dom'
import { Alert } from '../../components/Alert'
import { Button } from '../../components/Button'
import { FormField } from '../../components/FormField'
import { Money } from '../../components/Money'
import { useTranslation } from '../../i18n/languageContext'
import { readPendingDonation } from '../../lib/pendingDonation'
import { simulatePayment } from '../../services/donationService'
import { toApiError } from '../../services/errors'

function formatCardNumber(value: string) {
  return value.replace(/\D/g, '').slice(0, 16).replace(/(.{4})/g, '$1 ').trim()
}

function formatExpiry(value: string) {
  const digits = value.replace(/\D/g, '').slice(0, 4)
  return digits.length > 2 ? `${digits.slice(0, 2)}/${digits.slice(2)}` : digits
}

/**
 * Sanadawy: the development stand-in for the payment provider page, built like a
 * Paymob card checkout. The backend answers 404 outside Development.
 */
export function FakePaymentPage() {
  const { t } = useTranslation()
  const navigate = useNavigate()
  const { gatewayRef = '' } = useParams()
  const pendingDonation = readPendingDonation()
  const matches = pendingDonation?.gatewayRef === gatewayRef
  const guestReceiptToken =
    matches && pendingDonation?.kind === 'guest' ? pendingDonation.receiptToken : undefined
  const amount = matches ? pendingDonation?.amount ?? null : null
  const fee = matches ? pendingDonation?.fee ?? null : null
  const currency = matches ? pendingDonation?.currency ?? null : null
  const total = amount !== null && fee !== null ? amount + fee : amount
  const [cardNumber, setCardNumber] = useState('')
  const [cardName, setCardName] = useState('')
  const [expiry, setExpiry] = useState('')
  const [cvv, setCvv] = useState('')
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState<string | null>(null)

  async function run(succeeded: boolean) {
    setBusy(true)
    setError(null)
    try {
      await simulatePayment(gatewayRef, succeeded, guestReceiptToken)
      navigate('/payments/return')
    } catch (err) {
      setError(toApiError(err).message)
      setBusy(false)
    }
  }

  if (!import.meta.env.DEV) {
    return (
      <main className="fake-payment-page">
        <section className="card fake-payment-card">
          <Alert variant="error">{t('donation.fakeGateway.notAvailable')}</Alert>
        </section>
      </main>
    )
  }

  return (
    <main className="fake-payment-page">
      <div className="gateway" aria-labelledby="gateway-title">
        <header className="gateway__bar">
          <span className="gateway__brand">
            <span className="gateway__brand-mark" aria-hidden="true">س</span>
            {t('donation.fakeGateway.brand')}
            <small dir="ltr">{t('donation.fakeGateway.brandLatin')}</small>
          </span>
          <span className="gateway__secure">{t('donation.fakeGateway.secure')}</span>
        </header>
        <p className="gateway__trial">{t('donation.fakeGateway.trial')}</p>
        <div className="gateway__body">
          <aside className="gateway__summary">
            <div>
              <span className="gateway__label">{t('donation.fakeGateway.payTo')}</span>
              <p className="gateway__org">{t('donation.fakeGateway.organization')}</p>
            </div>
            {total !== null && (
              <dl className="gateway__amounts">
                <div>
                  <dt>{t('donation.amount')}</dt>
                  <dd><Money value={amount} currency={currency} /></dd>
                </div>
                {fee !== null && (
                  <div>
                    <dt>{t('donation.fee')}</dt>
                    <dd><Money value={fee} currency={currency} /></dd>
                  </div>
                )}
                <div className="gateway__total">
                  <dt>{t('donation.total')}</dt>
                  <dd><Money value={total} currency={currency} /></dd>
                </div>
              </dl>
            )}
            <div>
              <span className="gateway__label">{t('donation.fakeGateway.ref')}</span>
              <code className="gateway__ref" dir="ltr">{gatewayRef}</code>
            </div>
          </aside>
          <section className="gateway__form" aria-busy={busy}>
            <h1 className="gateway__title" id="gateway-title">{t('donation.fakeGateway.cardTitle')}</h1>
            <ul className="gateway__logos" aria-label={t('donation.fakeGateway.logosLabel')}>
              <li className="gateway__logo gateway__logo--visa" dir="ltr">VISA</li>
              <li className="gateway__logo gateway__logo--mastercard" dir="ltr">
                <span className="gateway__logo-circles" aria-hidden="true" />
                Mastercard
              </li>
              <li className="gateway__logo gateway__logo--meeza">
                meeza <small>ميزة</small>
              </li>
            </ul>
            {error && <Alert variant="error">{error}</Alert>}
            <FormField
              id="cardNumber"
              label={t('donation.fakeGateway.cardNumber')}
              value={cardNumber}
              onChange={(value) => setCardNumber(formatCardNumber(value))}
              inputMode="numeric"
              autoComplete="cc-number"
              hint={t('donation.fakeGateway.demoFields')}
            />
            <FormField
              id="cardName"
              label={t('donation.fakeGateway.cardName')}
              value={cardName}
              onChange={setCardName}
              autoComplete="cc-name"
            />
            <div className="gateway__row">
              <FormField
                id="expiry"
                label={t('donation.fakeGateway.expiry')}
                value={expiry}
                onChange={(value) => setExpiry(formatExpiry(value))}
                inputMode="numeric"
                autoComplete="cc-exp"
              />
              <FormField
                id="cvv"
                label={t('donation.fakeGateway.cvv')}
                value={cvv}
                onChange={(value) => setCvv(value.replace(/\D/g, '').slice(0, 4))}
                inputMode="numeric"
                autoComplete="cc-csc"
              />
            </div>
            <div className="gateway__actions" role="group" aria-label={t('donation.fakeGateway.title')}>
              <Button variant="primary" onClick={() => run(true)} disabled={busy}>
                {t('donation.fakeGateway.succeed')}
              </Button>
              <Button variant="secondary" onClick={() => run(false)} disabled={busy}>
                {t('donation.fakeGateway.fail')}
              </Button>
            </div>
            <p className="gateway__dev-note">{t('donation.fakeGateway.devTools')}</p>
          </section>
        </div>
        <footer className="gateway__footer">{t('donation.fakeGateway.footer')}</footer>
      </div>
    </main>
  )
}
