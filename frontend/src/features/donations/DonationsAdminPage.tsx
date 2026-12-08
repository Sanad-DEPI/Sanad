import { useCallback, useEffect, useState } from 'react'
import { Alert } from '../../components/Alert'
import { Button } from '../../components/Button'
import { FormField } from '../../components/FormField'
import { LoadingIndicator } from '../../components/LoadingIndicator'
import { useAuth } from '../auth/authContext'
import { getApiErrorMessage } from '../../services/errors'
import { listAllDonations, refundDonation, resolveDonationRefund } from '../../services/donationService'
import type { Donation } from '../../types/donation'
import { donationStatusLabels, donationStatusTone } from './donationLabels'

const moneyFormat = new Intl.NumberFormat('ar-EG', { style: 'currency', currency: 'EGP' })
const dateFormat = new Intl.DateTimeFormat('ar-EG', { dateStyle: 'medium' })

export function DonationsAdminPage() {
  const { hasRole } = useAuth()
  const isManager = hasRole('Manager')
  const [donations, setDonations] = useState<Donation[]>([])
  const [isLoading, setIsLoading] = useState(true)
  const [isBusy, setIsBusy] = useState(false)
  const [error, setError] = useState('')
  const [success, setSuccess] = useState('')
  const [selected, setSelected] = useState<Donation | null>(null)
  const [confirmedRefunded, setConfirmedRefunded] = useState('')
  const [reason, setReason] = useState('')
  const [formError, setFormError] = useState('')

  const load = useCallback(async () => {
    try {
      setDonations(await listAllDonations())
      setError('')
    } catch (reasonError: unknown) {
      setError(getApiErrorMessage(reasonError, 'تعذر تحميل التبرعات.'))
    } finally {
      setIsLoading(false)
    }
  }, [])

  useEffect(() => {
    void load()
  }, [load])

  async function handleRefund(donation: Donation) {
    setIsBusy(true)
    setError('')
    setSuccess('')
    try {
      await refundDonation(donation.id)
      setSuccess('تم تنفيذ الاسترداد أو تحويله إلى مراجعة يدوية.')
      await load()
    } catch (reasonError: unknown) {
      setError(getApiErrorMessage(reasonError, 'تعذر تنفيذ الاسترداد.'))
    } finally {
      setIsBusy(false)
    }
  }

  async function handleResolve() {
    if (!selected) return
    setFormError('')
    if (confirmedRefunded === '') {
      setFormError('حدد نتيجة الاسترداد.')
      return
    }
    if (!reason.trim()) {
      setFormError('السبب مطلوب.')
      return
    }

    setIsBusy(true)
    setError('')
    setSuccess('')
    try {
      await resolveDonationRefund(selected.id, {
        confirmedRefunded: confirmedRefunded === 'true',
        reason: reason.trim(),
      })
      setSuccess('تم تسجيل نتيجة الاسترداد.')
      setSelected(null)
      setConfirmedRefunded('')
      setReason('')
      await load()
    } catch (reasonError: unknown) {
      setError(getApiErrorMessage(reasonError, 'تعذر تسجيل نتيجة الاسترداد.'))
    } finally {
      setIsBusy(false)
    }
  }

  return (
    <section className="page" dir="rtl" lang="ar">
      <div className="page-heading">
        <h1>التبرعات</h1>
        <p className="muted">
          التبرعات المؤكدة تموّل الحالات المؤهلة. الاسترداد متاح للمدير فقط، وتسجيل نتيجة الاسترداد اليدوي متاح للمدير وأمين الصندوق.
        </p>
      </div>

      {error && <Alert variant="error">{error}</Alert>}
      {success && <Alert variant="success">{success}</Alert>}

      <div className="card">
        {isLoading ? (
          <LoadingIndicator label="جارٍ تحميل التبرعات…" />
        ) : donations.length === 0 ? (
          <p className="muted">لا توجد تبرعات.</p>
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
                  <th>إجراء</th>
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
                      {isManager && donation.status === 'Succeeded' && (
                        <Button variant="secondary" size="sm" disabled={isBusy} onClick={() => void handleRefund(donation)}>
                          استرداد
                        </Button>
                      )}
                      {(donation.status === 'RefundPending' || donation.status === 'RefundReview') && (
                        <Button
                          variant="ghost"
                          size="sm"
                          onClick={() => {
                            setSelected(donation)
                            setConfirmedRefunded('')
                            setReason('')
                            setFormError('')
                          }}
                        >
                          تسجيل النتيجة
                        </Button>
                      )}
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </div>

      {selected && (
        <div className="card card--stack">
          <h2>تسجيل نتيجة الاسترداد</h2>
          <p className="muted">التبرع: {selected.categoryName} — {moneyFormat.format(selected.amount)}</p>
          <div className="field">
            <label htmlFor="refundOutcome">نتيجة الاسترداد</label>
            <select
              id="refundOutcome"
              className="select"
              value={confirmedRefunded}
              onChange={(event) => setConfirmedRefunded(event.target.value)}
            >
              <option value="" disabled>اختر النتيجة</option>
              <option value="true">تم الاسترداد فعليًا</option>
              <option value="false">لم يتم الاسترداد</option>
            </select>
          </div>
          <FormField id="refundReason" label="السبب" value={reason} onChange={setReason} maxLength={1000} required />
          {formError && <Alert variant="error">{formError}</Alert>}
          <div className="action-row">
            <Button onClick={() => void handleResolve()} disabled={isBusy}>حفظ النتيجة</Button>
            <Button variant="secondary" onClick={() => setSelected(null)}>إلغاء</Button>
          </div>
        </div>
      )}
    </section>
  )
}
