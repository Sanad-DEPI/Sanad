import type { ReactNode } from 'react'
import { useState } from 'react'
import { Alert } from '../../components/Alert'
import { Button } from '../../components/Button'
import { Money } from '../../components/Money'
import { StatusBadge } from '../../components/StatusBadge'
import { useTranslation } from '../../i18n/languageContext'
import { saveBlob } from '../../lib/download'
import type { ReceiptLang } from '../../services/donationService'
import { toApiError } from '../../services/errors'
import type { DonationReceipt } from '../../types/donations'

interface Props {
  receipt: DonationReceipt
  fileName: string
  download: (lang: ReceiptLang) => Promise<{ blob: Blob; filename: string | null }>
}

/** Receipt details plus PDF download; the PDF language follows the current UI language. */
export function ReceiptView({ receipt, fileName, download }: Props) {
  const { t, language, formatDate } = useTranslation()
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState<string | null>(null)

  async function handleDownload() {
    if (busy) return
    setBusy(true)
    setError(null)
    try {
      const { blob, filename } = await download(language)
      saveBlob(blob, filename ?? fileName)
    } catch (reason) {
      setError(toApiError(reason).message || t('common.loadFailed'))
    } finally {
      setBusy(false)
    }
  }

  const rows: [string, ReactNode][] = [
    [t('donation.receiptNumber'), receipt.receiptNumber ?? '—'],
    [t('donation.purpose'), receipt.purpose ?? t('donation.generalFund')],
    [t('donation.amount'), <Money key="a" value={receipt.amount} currency={receipt.currency} />],
  ]
  if (receipt.fee !== null) rows.push([t('donation.fee'), <Money key="f" value={receipt.fee} currency={receipt.currency} />])
  rows.push([t('donation.status'), <StatusBadge key="s" status={receipt.status} />])
  if (receipt.dateUtc) rows.push([t('donation.date'), formatDate(receipt.dateUtc, { dateStyle: 'long', timeStyle: 'short' })])

  return (
    <article className="card card--stack">
      <dl className="detail-list">
        {rows.map(([label, value]) => (
          <div key={label} style={{ display: 'contents' }}>
            <dt>{label}</dt>
            <dd>{value}</dd>
          </div>
        ))}
        {receipt.organization.length > 0 && (
          <>
            <dt>{t('donation.organization')}</dt>
            <dd>
              {receipt.organization.map((line) => (
                <span key={line} style={{ display: 'block' }}>{line}</span>
              ))}
            </dd>
          </>
        )}
      </dl>
      {error && <Alert variant="error">{error}</Alert>}
      <div>
        <Button onClick={handleDownload} disabled={busy}>
          {busy ? t('donation.downloading') : t('donation.downloadPdf')}
        </Button>
      </div>
    </article>
  )
}
