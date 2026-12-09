import { Link, useParams } from 'react-router-dom'
import { DataState } from '../../components/DataState'
import { PageHeader } from '../../components/PageHeader'
import { useTranslation } from '../../i18n/languageContext'
import { useAsync } from '../../lib/useAsync'
import { downloadReceiptPdf, getReceipt } from '../../services/donationService'
import { ReceiptView } from './ReceiptView'

export function DonorReceiptPage() {
  const { t } = useTranslation()
  const { donationId = '' } = useParams()
  const state = useAsync(() => getReceipt(donationId), [donationId])

  return (
    <div className="page">
      <PageHeader
        title={t('donation.receiptPage.title')}
        actions={<Link className="button button--ghost" to="/donor/donations">{t('common.back')}</Link>}
      />
      <DataState state={state}>
        {(receipt) => (
          <ReceiptView
            receipt={receipt}
            fileName={`receipt-${receipt.receiptNumber ?? donationId}.pdf`}
            download={(lang) => downloadReceiptPdf(donationId, lang)}
          />
        )}
      </DataState>
    </div>
  )
}
