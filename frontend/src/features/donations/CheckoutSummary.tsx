import { Alert } from '../../components/Alert'
import { Money } from '../../components/Money'
import { useTranslation } from '../../i18n/languageContext'
import type { CheckoutResult } from '../../types/donations'

/**
 * Shown only when the backend created the donation but returned no payment link.
 * It lists what was recorded, then asks the donor to start again.
 */
export function CheckoutSummary({ result }: { result: CheckoutResult }) {
  const { t, formatDate } = useTranslation()

  const total = result.amount !== null && result.fee !== null ? result.amount + result.fee : null

  return (
    <section aria-live="polite" className="state-block">
      <h2 className="card__title">{t('donation.guest.summary')}</h2>
      <dl className="detail-list">
        <dt>{t('donation.amount')}</dt>
        <dd><Money value={result.amount} currency={result.currency} /></dd>
        {result.fee !== null && (
          <>
            <dt>{t('donation.fee')}</dt>
            <dd><Money value={result.fee} currency={result.currency} /></dd>
          </>
        )}
        {total !== null && (
          <>
            <dt>{t('donation.total')}</dt>
            <dd><Money value={total} currency={result.currency} /></dd>
          </>
        )}
        {result.expiresAtUtc && (
          <>
            <dt>{t('donation.expires')}</dt>
            <dd>{formatDate(result.expiresAtUtc, { dateStyle: 'medium', timeStyle: 'short' })}</dd>
          </>
        )}
      </dl>
      <Alert variant="error">{t('donation.guest.noPaymentUrl')}</Alert>
    </section>
  )
}
