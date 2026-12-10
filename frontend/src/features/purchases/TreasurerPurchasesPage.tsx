import { useState, type FormEvent } from 'react'
import { useSearchParams } from 'react-router-dom'
import { Alert } from '../../components/Alert'
import { Button } from '../../components/Button'
import { ConfirmPanel } from '../../components/ConfirmPanel'
import { FormField } from '../../components/FormField'
import { PageHeader } from '../../components/PageHeader'
import { useTranslation } from '../../i18n/languageContext'
import { isGuid } from '../../lib/guid'
import { shortId } from '../../lib/shortId'
import { completeNeedPurchase } from '../../services/allocationService'
import { toApiError } from '../../services/errors'
import { ResultView } from '../manager/ResultView'

interface Completed {
  purchaseId: string
  result: unknown
}

/**
 * Treasurer: complete a purchase the Manager requested. No endpoint lists purchases (the controllers
 * only have request and complete), so the Treasurer enters the purchase ID the Manager passes on; the
 * link `?purchaseId=` pre-fills it. A purchase completed in this session cannot be submitted twice.
 */
export function TreasurerPurchasesPage() {
  const { t } = useTranslation()
  const [params] = useSearchParams()
  const [purchaseId, setPurchaseId] = useState((params.get('purchaseId') ?? '').trim())
  const [reference, setReference] = useState('')
  const [errors, setErrors] = useState<{ purchaseId?: string; reference?: string }>({})
  const [confirming, setConfirming] = useState(false)
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState<string | null>(null)
  const [completed, setCompleted] = useState<Completed[]>([])

  function review(event: FormEvent) {
    event.preventDefault()
    const id = purchaseId.trim()
    const found: typeof errors = {}
    if (!isGuid(id)) found.purchaseId = t('treasurerPurchases.invalidId')
    else if (completed.some((entry) => entry.purchaseId.toLowerCase() === id.toLowerCase())) found.purchaseId = t('treasurerPurchases.alreadyDone')
    if (!reference.trim()) found.reference = t('treasurerPurchases.referenceRequired')
    setErrors(found)
    setError(null)
    if (Object.keys(found).length === 0) setConfirming(true)
  }

  async function complete() {
    if (busy) return
    const id = purchaseId.trim()
    setBusy(true)
    setError(null)
    try {
      const result = await completeNeedPurchase(id, reference.trim())
      setCompleted((current) => [{ purchaseId: id, result }, ...current])
      setConfirming(false)
      setPurchaseId('')
      setReference('')
    } catch (reason) {
      setConfirming(false)
      setError(toApiError(reason).message || t('common.loadFailed'))
    } finally {
      setBusy(false)
    }
  }

  return (
    <div className="page">
      <PageHeader title={t('treasurerPurchases.title')} intro={t('treasurerPurchases.intro')} />
      <Alert variant="info">{t('treasurerPurchases.limitation')}</Alert>

      <form onSubmit={review} noValidate className="card card--stack treasurer-purchases__form">
        {error && <Alert variant="error">{error}</Alert>}
        <FormField id="purchase-id" label={t('treasurerPurchases.purchaseId')} value={purchaseId} onChange={setPurchaseId} error={errors.purchaseId} hint={t('treasurerPurchases.purchaseIdHint')} required />
        <FormField id="purchase-reference" label={t('treasurerPurchases.reference')} value={reference} onChange={setReference} error={errors.reference} hint={t('treasurerPurchases.referenceHint')} required />
        {confirming ? (
          <ConfirmPanel
            title={t('treasurerPurchases.confirmTitle')}
            message={t('treasurerPurchases.confirmMessage', { id: shortId(purchaseId.trim()), reference: reference.trim() })}
            confirmLabel={t('treasurerPurchases.confirm')}
            busy={busy}
            onConfirm={() => void complete()}
            onCancel={() => setConfirming(false)}
          />
        ) : (
          <div><Button type="submit">{t('treasurerPurchases.submit')}</Button></div>
        )}
      </form>

      {completed.length > 0 && (
        <section className="card card--stack" aria-labelledby="purchases-done">
          <h2 id="purchases-done" className="card__title">{t('treasurerPurchases.completedTitle')}</h2>
          <p className="muted">{t('treasurerPurchases.completedNote')}</p>
          {completed.map((entry) => (
            <div key={entry.purchaseId} className="card--stack">
              <Alert variant="success">{t('treasurerPurchases.completedItem', { id: shortId(entry.purchaseId) })}</Alert>
              <ResultView data={entry.result} />
            </div>
          ))}
        </section>
      )}
    </div>
  )
}
