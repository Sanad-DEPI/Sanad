import { useState, type FormEvent } from 'react'
import { Link, useSearchParams } from 'react-router-dom'
import { Alert } from '../../components/Alert'
import { Button } from '../../components/Button'
import { FormField } from '../../components/FormField'
import { useTranslation } from '../../i18n/languageContext'
import { parseAmount } from '../../lib/amount'
import { fakeGatewayRefFromUrl, savePendingDonation } from '../../lib/pendingDonation'
import { AuthLayout } from '../../layouts/AuthLayout'
import { createGuestDonation } from '../../services/donationService'
import { toApiError } from '../../services/errors'
import { useCooldown } from '../auth/useCooldown'
import type { CheckoutResult } from '../../types/donations'
import { CheckoutSummary } from './CheckoutSummary'
import { PaymentMethods } from './PaymentMethods'

const emailPattern = /^[^\s@]+@[^\s@]+\.[^\s@]+$/

export function GuestDonatePage() {
  const { t } = useTranslation()
  const [params] = useSearchParams()
  // The homepage can pass a suggested amount; the user still confirms it here.
  const [amount, setAmount] = useState(() => params.get('amount') ?? '')
  const [email, setEmail] = useState('')
  const [errors, setErrors] = useState<{ amount?: string; email?: string }>({})
  const [formError, setFormError] = useState<string | null>(null)
  const [submitting, setSubmitting] = useState(false)
  const [result, setResult] = useState<CheckoutResult | null>(null)
  const [canProceed, setCanProceed] = useState(true)
  const [paymentMethod, setPaymentMethod] = useState('card')
  const cooldown = useCooldown()

  async function handleSubmit(event: FormEvent) {
    event.preventDefault()
    if (submitting || cooldown.active) return
    const parsed = parseAmount(amount)
    const next: typeof errors = {}
    if (parsed === null) next.amount = t('donation.amountInvalid')
    if (!email.trim()) next.email = t('donation.guest.emailRequired')
    else if (!emailPattern.test(email.trim())) next.email = t('donation.guest.emailInvalid')
    setErrors(next)
    setFormError(null)
    if (!canProceed) return
    if (parsed === null || Object.keys(next).length) return

    setSubmitting(true)
    try {
      const created = await createGuestDonation(parsed, email.trim(), paymentMethod)
      const fakeGatewayRef = fakeGatewayRefFromUrl(created.paymentUrl)
      if (created.donationId && created.receiptToken) {
        savePendingDonation({
          kind: 'guest',
          donationId: created.donationId,
          receiptToken: created.receiptToken,
          gatewayRef: fakeGatewayRef,
          paymentUrl: created.paymentUrl ?? undefined,
          amount: created.amount ?? undefined,
          fee: created.fee ?? undefined,
          currency: created.currency ?? undefined,
        })
      }
      // The gateway shows the amount, fee and total, so go straight to it. The simulation
      // page is served by this app, so open it on the current origin instead of the URL host.
      if (fakeGatewayRef) {
        window.location.assign(`/payments/fake/${encodeURIComponent(fakeGatewayRef)}`)
        return
      }
      if (created.paymentUrl) {
        window.location.assign(created.paymentUrl)
        return
      }
      setResult(created)
    } catch (error) {
      const apiError = toApiError(error)
      if (apiError.status === 429) {
        cooldown.start(apiError.retryAfterSeconds)
        setFormError(t('donation.rateLimited'))
      } else {
        setFormError(apiError.message || t('common.loadFailed'))
      }
    } finally {
      setSubmitting(false)
    }
  }

  return (
    <AuthLayout title={t('donation.guest.title')} intro={t('donation.guest.intro')}>
      {result ? (
        <CheckoutSummary result={result} />
      ) : (
        <form onSubmit={handleSubmit} noValidate>
          {formError && <Alert variant="error">{formError}</Alert>}
          <FormField id="amount" label={t('donation.amount')} value={amount} onChange={setAmount} error={errors.amount} inputMode="decimal" hint={t('donation.amountHint')} required />
          <FormField id="email" type="email" label={t('donation.guest.email')} value={email} onChange={setEmail} error={errors.email} autoComplete="email" required />
          <PaymentMethods onSelectionChange={(method, available) => { setPaymentMethod(method); setCanProceed(available) }} />
          {canProceed && (
            <Button type="submit" fullWidth disabled={submitting}>
              {submitting ? t('donation.submitting') : t('donation.submit')}
            </Button>
          )}
          <p className="muted">{t('donation.guest.generalOnly')}</p>
          <p className="auth-card__links">
            {t('donation.guest.haveAccount')} <Link to="/login">{t('auth.login.title')}</Link>
          </p>
        </form>
      )}
    </AuthLayout>
  )
}
