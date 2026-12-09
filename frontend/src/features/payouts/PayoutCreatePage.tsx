import { useState, type FormEvent } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import { Alert } from '../../components/Alert'
import { Button } from '../../components/Button'
import { ConfirmPanel } from '../../components/ConfirmPanel'
import { FormField } from '../../components/FormField'
import { PageHeader } from '../../components/PageHeader'
import { useTranslation } from '../../i18n/languageContext'
import { parseAmount } from '../../lib/amount'
import { validatePayoutForm, type PayoutFormErrors, type PayoutFormValues } from '../../lib/payout'
import { shortId } from '../../lib/shortId'
import { toApiError } from '../../services/errors'
import { createPayout } from '../../services/payoutService'

/** Manager: request a payout for a case. The payout still needs the Manager's authorization and the Auditor's approval. */
export function PayoutCreatePage() {
  const { t, formatNumber } = useTranslation()
  const navigate = useNavigate()
  const [values, setValues] = useState<PayoutFormValues>({ caseId: '', amount: '', method: '' })
  const [errors, setErrors] = useState<PayoutFormErrors>({})
  const [confirming, setConfirming] = useState(false)
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState<string | null>(null)

  const set = (key: keyof PayoutFormValues) => (value: string) => setValues((current) => ({ ...current, [key]: value }))
  const amount = parseAmount(values.amount)

  function review(event: FormEvent) {
    event.preventDefault()
    const found = validatePayoutForm(values)
    setErrors(found)
    setError(null)
    if (Object.keys(found).length === 0) setConfirming(true)
  }

  async function create() {
    if (busy || amount === null) return
    setBusy(true)
    setError(null)
    try {
      const payout = await createPayout({ caseId: values.caseId.trim(), amount, method: values.method.trim() })
      navigate(payout.id ? `/payouts/${payout.id}` : '/payouts', { replace: true })
    } catch (reason) {
      setConfirming(false)
      setError(toApiError(reason).message || t('common.loadFailed'))
    } finally {
      setBusy(false)
    }
  }

  const errorText = (key: keyof PayoutFormValues) => {
    const code = errors[key]
    return code ? t(`payouts.create.errors.${code}`) : undefined
  }

  return (
    <div className="page">
      <PageHeader title={t('payouts.create.title')} intro={t('payouts.create.intro')} actions={<Link to="/payouts">{t('common.back')}</Link>} />
      <form onSubmit={review} noValidate className="card card--stack">
        {error && <Alert variant="error">{error}</Alert>}
        <FormField id="payout-case" label={t('payouts.caseId')} value={values.caseId} onChange={set('caseId')} error={errorText('caseId')} hint={t('payouts.create.caseHint')} required />
        <FormField id="payout-amount" label={t('payouts.amount')} value={values.amount} onChange={set('amount')} error={errorText('amount')} hint={t('payouts.create.amountHint')} inputMode="decimal" required />
        <FormField id="payout-method" label={t('payouts.method')} value={values.method} onChange={set('method')} hint={t('payouts.create.methodHint')} />
        {confirming && amount !== null ? (
          <ConfirmPanel
            title={t('payouts.create.confirmTitle')}
            message={t('payouts.create.confirmMessage', { caseId: shortId(values.caseId.trim()), amount: `${formatNumber(amount, { minimumFractionDigits: 0, maximumFractionDigits: 2 })} ${t('currency.egp')}` })}
            confirmLabel={t('payouts.create.confirm')}
            busy={busy}
            onConfirm={() => void create()}
            onCancel={() => setConfirming(false)}
          />
        ) : (
          <div><Button type="submit">{t('payouts.create.submit')}</Button></div>
        )}
      </form>
    </div>
  )
}
