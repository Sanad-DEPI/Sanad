import { useEffect, useState } from 'react'
import { Link, useParams, useSearchParams } from 'react-router-dom'
import { Alert } from '../../components/Alert'
import { Button } from '../../components/Button'
import { Card } from '../../components/Card'
import { LoadingIndicator } from '../../components/LoadingIndicator'
import { getApiErrorMessage } from '../../services/errors'
import { getDonationReceipt, getGuestDonationReceipt } from '../../services/donationService'
import type { DonationReceipt } from '../../types/donation'

const moneyFormat = new Intl.NumberFormat('ar-EG', { style: 'currency', currency: 'EGP' })
const dateFormat = new Intl.DateTimeFormat('ar-EG', { dateStyle: 'long', timeStyle: 'short' })

interface ReceiptPageProps {
  guest?: boolean
}

export function ReceiptPage({ guest = false }: ReceiptPageProps) {
  const { donationId } = useParams<{ donationId: string }>()
  const [searchParams] = useSearchParams()
  const [receipt, setReceipt] = useState<DonationReceipt | null>(null)
  const [isLoading, setIsLoading] = useState(true)
  const [error, setError] = useState('')

  useEffect(() => {
    let active = true
    if (!donationId) {
      setError('رقم التبرع مفقود.')
      setIsLoading(false)
      return
    }

    const request = guest
      ? getGuestDonationReceipt(donationId, searchParams.get('token') ?? '')
      : getDonationReceipt(donationId)

    request
      .then((item) => {
        if (active) setReceipt(item)
      })
      .catch((reason: unknown) => {
        if (active) setError(getApiErrorMessage(reason, 'تعذر تحميل الإيصال.'))
      })
      .finally(() => {
        if (active) setIsLoading(false)
      })

    return () => {
      active = false
    }
  }, [donationId, guest, searchParams])

  return (
    <section className="page" dir="rtl" lang="ar">
      <div className="page-heading">
        <h1>إيصال التبرع</h1>
        <p className="muted">الإيصال متاح بعد نجاح الدفع فقط، ويصدر من سجل التبرع المحفوظ.</p>
      </div>

      {isLoading ? (
        <LoadingIndicator label="جارٍ تحميل الإيصال…" />
      ) : error ? (
        <Alert variant="error">{error}</Alert>
      ) : receipt ? (
        <Card title={`إيصال رقم ${receipt.receiptNumber}`}>
          <dl className="receipt-grid">
            <dt>الجهة</dt>
            <dd>{receipt.organizationName}</dd>
            <dt>المتبرع</dt>
            <dd>{receipt.donorDisplayName}</dd>
            <dt>الغرض</dt>
            <dd>{receipt.purpose}</dd>
            <dt>المبلغ</dt>
            <dd>{moneyFormat.format(receipt.amount)}</dd>
            <dt>الرسوم</dt>
            <dd>{moneyFormat.format(receipt.feeAmount)}</dd>
            <dt>الحالة</dt>
            <dd>{receipt.status}</dd>
            <dt>تاريخ الإنشاء</dt>
            <dd>{dateFormat.format(new Date(receipt.createdAt))}</dd>
            <dt>تاريخ التأكيد</dt>
            <dd>{receipt.confirmedAt ? dateFormat.format(new Date(receipt.confirmedAt)) : '—'}</dd>
          </dl>
          <div className="action-row">
            <Button variant="secondary" onClick={() => window.print()}>
              طباعة
            </Button>
            {!guest && <Link className="button button--ghost" to="/donor/donations">تبرعاتي</Link>}
          </div>
        </Card>
      ) : null}
    </section>
  )
}
