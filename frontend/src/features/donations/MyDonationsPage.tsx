import { useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import { Alert } from '../../components/Alert'
import { LoadingIndicator } from '../../components/LoadingIndicator'
import { getApiErrorMessage } from '../../services/errors'
import { listMyDonations } from '../../services/donationService'
import type { Donation } from '../../types/donation'
import { donationStatusLabels, donationStatusTone } from './donationLabels'

const moneyFormat = new Intl.NumberFormat('ar-EG', { style: 'currency', currency: 'EGP' })
const dateFormat = new Intl.DateTimeFormat('ar-EG', { dateStyle: 'medium' })

export function MyDonationsPage() {
  const [donations, setDonations] = useState<Donation[]>([])
  const [isLoading, setIsLoading] = useState(true)
  const [error, setError] = useState('')

  useEffect(() => {
    let active = true
    listMyDonations()
      .then((items) => {
        if (active) setDonations(items)
      })
      .catch((reason: unknown) => {
        if (active) setError(getApiErrorMessage(reason, 'تعذر تحميل تبرعاتي.'))
      })
      .finally(() => {
        if (active) setIsLoading(false)
      })
    return () => {
      active = false
    }
  }, [])

  return (
    <section className="page" dir="rtl" lang="ar">
      <div className="page-heading">
        <h1>تبرعاتي</h1>
        <p className="muted">تعرض هذه الصفحة تبرعاتك وحالتها فقط.</p>
      </div>

      {error && <Alert variant="error">{error}</Alert>}

      <div className="card">
        {isLoading ? (
          <LoadingIndicator label="جارٍ تحميل التبرعات…" />
        ) : donations.length === 0 ? (
          <p className="muted">لا توجد تبرعات بعد.</p>
        ) : (
          <div className="data-table-wrap">
            <table className="data-table">
              <thead>
                <tr>
                  <th>الفئة</th>
                  <th>المبلغ</th>
                  <th>الرسوم</th>
                  <th>الحالة</th>
                  <th>التاريخ</th>
                  <th>الإيصال</th>
                </tr>
              </thead>
              <tbody>
                {donations.map((donation) => (
                  <tr key={donation.id}>
                    <td>{donation.categoryName}</td>
                    <td>{moneyFormat.format(donation.amount)}</td>
                    <td>{moneyFormat.format(donation.feeAmount)}</td>
                    <td>
                      <span className={`chip chip--${donationStatusTone[donation.status] ?? 'muted'}`}>
                        {donationStatusLabels[donation.status] ?? donation.status}
                      </span>
                    </td>
                    <td>{dateFormat.format(new Date(donation.createdAt))}</td>
                    <td>
                      {donation.status === 'Succeeded' || donation.status === 'Refunded' ? (
                        <Link to={`/donor/donations/${donation.id}/receipt`}>عرض الإيصال</Link>
                      ) : (
                        <span className="muted">—</span>
                      )}
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </div>

      <Link to="/donate" className="button">تبرع جديد</Link>
    </section>
  )
}
