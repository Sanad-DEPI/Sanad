import { useState, type FormEvent } from 'react'
import { useSearchParams } from 'react-router-dom'
import { Alert } from '../../components/Alert'
import { Button } from '../../components/Button'
import { DataState } from '../../components/DataState'
import { FormField } from '../../components/FormField'
import { PageHeader } from '../../components/PageHeader'
import { useTranslation } from '../../i18n/languageContext'
import { parseAmount } from '../../lib/amount'
import { categoryLabel } from '../../lib/categoryLabel'
import { fakeGatewayRefFromUrl, savePendingDonation } from '../../lib/pendingDonation'
import { useAsync } from '../../lib/useAsync'
import { createDonation, listCategories } from '../../services/donationService'
import { toApiError } from '../../services/errors'
import type { CheckoutResult, DonationCategory } from '../../types/donations'
import { useCooldown } from '../auth/useCooldown'
import { CheckoutSummary } from './CheckoutSummary'
import { PaymentMethods } from './PaymentMethods'

export function DonatePage() {
  const { t, language } = useTranslation()
  const [params] = useSearchParams()
  const categories = useAsync(listCategories, [])
  const [categoryId, setCategoryId] = useState('')
  const [amount, setAmount] = useState(() => params.get('amount') ?? '')
  const [errors, setErrors] = useState<{ amount?: string; category?: string }>({})
  const [formError, setFormError] = useState<string | null>(null)
  const [submitting, setSubmitting] = useState(false)
  const [result, setResult] = useState<CheckoutResult | null>(null)
  const [canProceed, setCanProceed] = useState(true)
  const [paymentMethod, setPaymentMethod] = useState('card')
  const cooldown = useCooldown()

  const label = (category: DonationCategory) => categoryLabel(t, category.name, language, category.id)

  const generalId =
    categories.data?.find((category) => {
      const name = category.name.plain ?? category.name.en ?? category.name.ar ?? ''
      return name.trim().toLowerCase() === 'general'
    })?.id ?? ''
  const selectedCategoryId = categoryId || generalId

  async function handleSubmit(event: FormEvent) {
    event.preventDefault()
    if (submitting || cooldown.active) return
    const parsed = parseAmount(amount)
    const next: typeof errors = {}
    if (parsed === null) next.amount = t('donation.amountInvalid')
    if (!selectedCategoryId) next.category = t('donation.categoryRequired')
    setErrors(next)
    setFormError(null)
    if (!canProceed) return
    if (parsed === null || Object.keys(next).length) return

    setSubmitting(true)
    try {
      const created = await createDonation(selectedCategoryId, parsed, paymentMethod)
      const fakeGatewayRef = fakeGatewayRefFromUrl(created.paymentUrl)
      if (created.donationId) {
        savePendingDonation({
          kind: 'donor',
          donationId: created.donationId,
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
    <div className="page donation-page">
      <PageHeader title={t('donation.donor.title')} intro={t('donation.donor.intro')} />
      <section className="card">
        {result ? (
          <CheckoutSummary result={result} />
        ) : (
          <DataState state={categories} isEmpty={(list) => list.length === 0} emptyText={t('donation.noCategories')}>
            {(list) => (
              <form onSubmit={handleSubmit} noValidate>
                {formError && <Alert variant="error">{formError}</Alert>}
                <div className="form-field">
                  <label htmlFor="category">{t('donation.category')}</label>
                  <select id="category" value={selectedCategoryId} onChange={(event) => setCategoryId(event.target.value)} aria-invalid={Boolean(errors.category)}>
                    <option value="">{t('donation.chooseCategory')}</option>
                    {list.map((category) => (
                      <option key={category.id} value={category.id}>{label(category)}</option>
                    ))}
                  </select>
                  {errors.category && <span className="field-error">{errors.category}</span>}
                </div>
                <FormField id="amount" label={t('donation.amount')} value={amount} onChange={setAmount} error={errors.amount} inputMode="decimal" hint={t('donation.amountHint')} required />
                <PaymentMethods onSelectionChange={(method, available) => { setPaymentMethod(method); setCanProceed(available) }} />
                {canProceed && (
                  <Button type="submit" fullWidth disabled={submitting || cooldown.active}>
                    {submitting ? t('donation.submitting') : t('donation.submit')}
                  </Button>
                )}

              </form>
            )}
          </DataState>
        )}
      </section>
    </div>
  )
}
