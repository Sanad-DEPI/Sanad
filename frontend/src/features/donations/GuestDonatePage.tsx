import { useState, type FormEvent } from 'react'
import { Link } from 'react-router-dom'
import { Alert } from '../../components/Alert'
import { Button } from '../../components/Button'
import { FormField } from '../../components/FormField'
import { getApiErrorMessage } from '../../services/errors'
import { createGuestDonation } from '../../services/donationService'
import type { GuestDonationResult } from '../../types/donation'

const moneyFormat = new Intl.NumberFormat('ar-EG', { style: 'currency', currency: 'EGP' })
const emailPattern = /^[^\s@]+@[^\s@]+\.[^\s@]+$/

export function GuestDonatePage() {
  const [amount, setAmount] = useState('')
  const [email, setEmail] = useState('')
  const [isBusy, setIsBusy] = useState(false)
  const [error, setError] = useState('')
  const [result, setResult] = useState<GuestDonationResult | null>(null)

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    setError('')

    const value = Number(amount)
    if (amount.trim() === '' || Number.isNaN(value) || value <= 0) {
      setError('أدخل مبلغًا صحيحًا أكبر من صفر.')
      return
    }
    if (!emailPattern.test(email.trim())) {
      setError('أدخل بريدًا إلكترونيًا صحيحًا لاستلام الإيصال.')
      return
    }

    setIsBusy(true)
    try {
      setResult(await createGuestDonation({ amount: value, receiptEmail: email.trim() }))
      setAmount('')
    } catch (reason: unknown) {
      setError(getApiErrorMessage(reason, 'تعذر إنشاء التبرع.'))
    } finally {
      setIsBusy(false)
    }
  }

  return (
    <div className="login-page" dir="rtl" lang="ar">
      <section className="login-card" aria-labelledby="guest-donate-heading">
        <div className="login-brand">
          <span className="brand-mark">S</span>
          <span>SANAD</span>
        </div>
        <h1 id="guest-donate-heading">تبرع كزائر</h1>
        <p className="muted">
          التبرع كزائر يذهب إلى الصندوق العام فقط. لا نطلب حسابًا ولا نطلب اختيار حالة أو فئة.
        </p>

        {error && <Alert variant="error">{error}</Alert>}

        {!result ? (
          <form className="stack" onSubmit={handleSubmit} noValidate>
            <FormField
              id="guestAmount"
              label="المبلغ (ج.م)"
              type="number"
              inputMode="decimal"
              min={0}
              step={0.01}
              value={amount}
              onChange={setAmount}
              required
            />
            <FormField
              id="guestReceiptEmail"
              label="البريد الإلكتروني للإيصال"
              type="email"
              value={email}
              onChange={setEmail}
              autoComplete="email"
              required
            />
            <Button type="submit" fullWidth disabled={isBusy}>
              {isBusy ? 'جارٍ الإرسال…' : 'متابعة الدفع'}
            </Button>
          </form>
        ) : (
          <div className="stack">
            <Alert variant="info">
              تم إنشاء التبرع بمبلغ {moneyFormat.format(result.amount)}. أكمل الدفع من بوابة الدفع.
            </Alert>
            <p className="mono" dir="ltr">{result.paymentUrl}</p>
            <a className="button" href={result.paymentUrl} target="_blank" rel="noreferrer">
              فتح صفحة الدفع
            </a>
            <p className="muted">
              بعد نجاح الدفع يمكنك عرض الإيصال من الزر التالي. احتفظ بهذا الرابط لأنه وسيلة الوصول الوحيدة
              إلى الإيصال.
            </p>
            <Link
              className="button button--ghost"
              to={`/receipts/guest/${result.donationId}?token=${encodeURIComponent(result.receiptToken)}`}
            >
              عرض إيصال الزائر
            </Link>
          </div>
        )}

        <p className="auth-switch">
          لديك حساب؟ <Link to="/login">تسجيل الدخول</Link>
        </p>
      </section>
    </div>
  )
}
