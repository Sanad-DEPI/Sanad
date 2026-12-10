import { useState } from 'react'
import { useNavigate, useParams } from 'react-router-dom'
import { Alert } from '../../components/Alert'
import { Button } from '../../components/Button'
import { useTranslation } from '../../i18n/languageContext'
import { readPendingDonation } from '../../lib/pendingDonation'
import { simulatePayment } from '../../services/donationService'
import { toApiError } from '../../services/errors'

/** Development-only stand-in for the payment provider page. The backend answers 404 outside Development. */
export function FakePaymentPage() {
  const { t } = useTranslation()
  const navigate = useNavigate()
  const { gatewayRef = '' } = useParams()
  const pendingDonation = readPendingDonation()
  const guestReceiptToken =
    pendingDonation?.kind === 'guest' && pendingDonation.gatewayRef === gatewayRef
      ? pendingDonation.receiptToken
      : undefined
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
      <section className="card fake-payment-card" aria-labelledby="fake-payment-title" aria-busy={busy}>
        <div className="fake-payment-card__heading">
          <span className="brand-mark fake-payment-card__mark" aria-hidden="true">س</span>
          <h1 className="fake-payment-card__title" id="fake-payment-title">
            {t('donation.fakeGateway.title')}
          </h1>
        </div>
        <p className="fake-payment-card__intro">{t('donation.fakeGateway.intro')}</p>
        <div className="fake-payment-card__reference">
          <span className="fake-payment-card__reference-label">{t('donation.fakeGateway.ref')}</span>
          <code className="fake-payment-card__reference-value" dir="ltr">{gatewayRef}</code>
        </div>
        {error && <Alert variant="error">{error}</Alert>}
        <div className="fake-payment-card__actions" role="group" aria-label={t('donation.fakeGateway.title')}>
          <Button variant="primary" onClick={() => run(true)} disabled={busy} fullWidth>
            {t('donation.fakeGateway.succeed')}
          </Button>
          <Button variant="secondary" onClick={() => run(false)} disabled={busy} fullWidth>
            {t('donation.fakeGateway.fail')}
          </Button>
        </div>
      </section>
    </main>
  )
}
