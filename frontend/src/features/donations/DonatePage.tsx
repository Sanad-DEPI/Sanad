import { useEffect, useState, type FormEvent } from 'react'
import { Link } from 'react-router-dom'
import { Alert } from '../../components/Alert'
import { Button } from '../../components/Button'
import { Card } from '../../components/Card'
import { FormField } from '../../components/FormField'
import { LoadingIndicator } from '../../components/LoadingIndicator'
import { SelectField } from '../../components/SelectField'
import { getApiErrorMessage } from '../../services/errors'
import { createDonation, listDonationCategories, listMyDonations } from '../../services/donationService'
import type { CreateDonationResult, DonationCategory } from '../../types/donation'

const moneyFormat = new Intl.NumberFormat('ar-EG', { style: 'currency', currency: 'EGP' })

export function DonatePage() {
  const [categories, setCategories] = useState<DonationCategory[]>([])
  const [categoryId, setCategoryId] = useState('')
  const [amount, setAmount] = useState('')
  const [isLoading, setIsLoading] = useState(true)
  const [isBusy, setIsBusy] = useState(false)
  const [loadError, setLoadError] = useState('')
  const [fieldError, setFieldError] = useState('')
  const [submitError, setSubmitError] = useState('')
  const [result, setResult] = useState<CreateDonationResult | null>(null)
  const [status, setStatus] = useState('')

  useEffect(() => {
    let active = true
    listDonationCategories()
      .then((items) => {
        if (active) setCategories(items)
      })
      .catch((reason: unknown) => {
        if (active) setLoadError(getApiErrorMessage(reason, 'تعذر تحميل فئات التبرع.'))
      })
      .finally(() => {
        if (active) setIsLoading(false)
      })
    return () => {
      active = false
    }
  }, [])

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    setFieldError('')
    setSubmitError('')
    setStatus('')

    const value = Number(amount)
    if (!categoryId) {
      setFieldError('اختر فئة التبرع.')
      return
    }
    if (amount.trim() === '' || Number.isNaN(value) || value <= 0) {
      setFieldError('أدخل مبلغًا صحيحًا أكبر من صفر.')
      return
    }

    setIsBusy(true)
    try {
      setResult(await createDonation({ categoryId, amount: value }))
      setAmount('')
    } catch (reason: unknown) {
      setSubmitError(getApiErrorMessage(reason, 'تعذر إنشاء التبرع.'))
    } finally {
      setIsBusy(false)
    }
  }

  async function refreshStatus() {
    if (!result) return
    setIsBusy(true)
    try {
      const donations = await listMyDonations()
      const current = donations.find((item) => item.id === result.donationId)
      setStatus(current ? current.status : 'لم يتم العثور على التبرع بعد.')
    } catch (reason: unknown) {
      setSubmitError(getApiErrorMessage(reason, 'تعذر تحديث حالة التبرع.'))
    } finally {
      setIsBusy(false)
    }
  }

  return (
    <section className="page" dir="rtl" lang="ar">
      <div className="page-heading">
        <h1>التبرع</h1>
        <p className="muted">اختر فئة التبرع وأدخل المبلغ. التبرع العام يخدم الحالات المؤهلة، والتبرع المخصص يخدم احتياجات الفئة المطابقة فقط.</p>
      </div>

      {loadError && <Alert variant="error">{loadError}</Alert>}

      {isLoading ? (
        <LoadingIndicator label="جارٍ تحميل فئات التبرع…" />
      ) : (
        <Card title="تبرع جديد">
          <form className="stack" onSubmit={handleSubmit} noValidate>
            <SelectField
              id="donationCategory"
              label="فئة التبرع"
              value={categoryId}
              onChange={setCategoryId}
              placeholder="اختر الفئة"
              options={categories.map((category) => ({ value: category.id, label: category.name }))}
              required
            />
            <FormField
              id="donationAmount"
              label="المبلغ (ج.م)"
              type="number"
              inputMode="decimal"
              value={amount}
              onChange={setAmount}
              min={0}
              step={0.01}
              required
              error={fieldError}
            />
            {submitError && <Alert variant="error">{submitError}</Alert>}
            <div className="action-row">
              <Button type="submit" disabled={isBusy}>
                {isBusy ? 'جارٍ الإرسال…' : 'إنشاء التبرع'}
              </Button>
            </div>
          </form>
        </Card>
      )}

      {result && (
        <Card title="إتمام الدفع">
          <p>
            تم إنشاء التبرع بمبلغ {moneyFormat.format(result.amount)}. أكمل الدفع من بوابة الدفع، ثم حدّث الحالة.
          </p>
          <p className="mono" dir="ltr">{result.paymentUrl}</p>
          <div className="action-row">
            <a className="button" href={result.paymentUrl} target="_blank" rel="noreferrer">
              فتح صفحة الدفع
            </a>
            <Button variant="secondary" onClick={() => void refreshStatus()} disabled={isBusy}>
              تحديث الحالة
            </Button>
          </div>
          {status && <Alert variant="info">حالة التبرع: {status}</Alert>}
        </Card>
      )}

      <Link to="/donor/donations" className="button button--ghost">تبرعاتي</Link>
    </section>
  )
}
