import { Link, useParams, useSearchParams } from 'react-router-dom'
import { Alert } from '../../components/Alert'
import { DataState } from '../../components/DataState'
import { useTranslation } from '../../i18n/languageContext'
import { useAsync } from '../../lib/useAsync'
import { readPendingDonation } from '../../lib/pendingDonation'
import { AuthLayout } from '../../layouts/AuthLayout'
import { downloadGuestReceiptPdf, getGuestReceipt } from '../../services/donationService'
import { ReceiptView } from './ReceiptView'

export function GuestReceiptPage() {
  const { t } = useTranslation()
  const { donationId = '' } = useParams()
  const [params] = useSearchParams()
  // The token saved at checkout wins; a ?token= link (for example from a receipt email) is the fallback.
  const pending = readPendingDonation()
  const token = (pending?.donationId === donationId ? pending.receiptToken : undefined) ?? params.get('token') ?? ''
  const state = useAsync(() => (token ? getGuestReceipt(donationId, token) : Promise.reject(new Error(''))), [donationId, token])

  return (
    <AuthLayout title={t('donation.receiptPage.title')} wide>
      {!token ? (
        <Alert variant="error">{t('donation.receiptPage.guestMissingToken')}</Alert>
      ) : (
        <DataState state={state}>
          {(receipt) => (
            <ReceiptView
              receipt={receipt}
              fileName={`receipt-${receipt.receiptNumber ?? donationId}.pdf`}
              download={(lang) => downloadGuestReceiptPdf(donationId, token, lang)}
            />
          )}
        </DataState>
      )}
      <p className="auth-card__links">
        <Link to="/">{t('status.backHome')}</Link>
      </p>
    </AuthLayout>
  )
}
