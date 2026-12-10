import { useState, type FormEvent } from 'react'
import { Link, useSearchParams } from 'react-router-dom'
import { Alert } from '../../components/Alert'
import { Button } from '../../components/Button'
import { ConfirmPanel } from '../../components/ConfirmPanel'
import { DataState } from '../../components/DataState'
import { FormField } from '../../components/FormField'
import { Money } from '../../components/Money'
import { PageHeader } from '../../components/PageHeader'
import { StatusBadge } from '../../components/StatusBadge'
import { useTranslation } from '../../i18n/languageContext'
import { isGuid } from '../../lib/guid'
import { canRequestPurchase, hasPurchaseStarted, isFundedNeed } from '../../lib/needPurchase'
import { shortId } from '../../lib/shortId'
import { useAsync } from '../../lib/useAsync'
import { requestNeedPurchase } from '../../services/allocationService'
import { toApiError } from '../../services/errors'
import { listOfficerNeeds } from '../../services/staffService'
import type { OfficerNeed } from '../../types/staff'
import { ResultView } from '../manager/ResultView'

/** Manager: the needs of one case, and a purchase request for each funded need. The Treasurer completes the purchase. */
export function ManagerNeedsPage() {
  const { t } = useTranslation()
  const [params, setParams] = useSearchParams()
  const caseId = (params.get('caseId') ?? '').trim()
  const validCase = isGuid(caseId)
  const [caseInput, setCaseInput] = useState(caseId)
  const [caseError, setCaseError] = useState<string | null>(null)
  const state = useAsync(() => (validCase ? listOfficerNeeds(caseId) : Promise.resolve([] as OfficerNeed[])), [caseId, validCase])

  const [asking, setAsking] = useState<OfficerNeed | null>(null)
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState<string | null>(null)
  const [purchase, setPurchase] = useState<unknown>(null)

  function openCase(event: FormEvent) {
    event.preventDefault()
    const trimmed = caseInput.trim()
    if (!isGuid(trimmed)) {
      setCaseError(t('allocations.invalidCase'))
      return
    }
    setCaseError(null)
    setPurchase(null)
    setAsking(null)
    setParams({ caseId: trimmed })
  }

  async function request(need: OfficerNeed) {
    if (busy) return
    setBusy(true)
    setError(null)
    try {
      setPurchase(await requestNeedPurchase(need.id))
      setAsking(null)
      state.reload()
    } catch (reason) {
      setError(toApiError(reason).message || t('common.loadFailed'))
    } finally {
      setBusy(false)
    }
  }

  return (
    <div className="page">
      <PageHeader title={t('purchases.title')} intro={t('purchases.intro')} actions={validCase ? <Link to={`/manager/cases/${caseId}`}>{t('purchases.toCase')}</Link> : undefined} />

      <form onSubmit={openCase} noValidate className="card manager-needs__filter">
        <div className="filter-row">
          <FormField id="needs-case" label={t('allocations.browse.case')} value={caseInput} onChange={setCaseInput} error={caseError ?? undefined} hint={t('purchases.caseHint')} required />
          <Button type="submit" variant="secondary">{t('purchases.load')}</Button>
        </div>
      </form>

      {!validCase && caseId !== '' && <Alert variant="error">{t('allocations.invalidCase')}</Alert>}
      {!validCase && caseId === '' && <p className="muted state-block">{t('purchases.pickCase')}</p>}

      {validCase && (
        <section className="card card--stack" aria-labelledby="needs-title">
          <h2 id="needs-title" className="card__title">{t('purchases.needsOf', { id: shortId(caseId) })}</h2>
          {error && <Alert variant="error">{error}</Alert>}
          {purchase !== null && (
            <div className="card--stack">
              <Alert variant="success">{t('purchases.requested')}</Alert>
              <ResultView data={purchase} />
              <p className="muted">{t('purchases.treasurerNext')}</p>
            </div>
          )}
          {asking && (
            <ConfirmPanel
              title={t('purchases.confirmTitle')}
              message={t('purchases.confirmMessage', { need: asking.description ?? shortId(asking.id) })}
              confirmLabel={t('purchases.request')}
              busy={busy}
              onConfirm={() => void request(asking)}
              onCancel={() => setAsking(null)}
            />
          )}
          <DataState state={state} isEmpty={(list) => list.length === 0} emptyText={t('staff.needs.none')}>
            {(list) => (
              <div className="table-wrap">
                <table className="table">
                  <thead>
                    <tr>
                      <th scope="col">{t('staff.needs.description')}</th>
                      <th scope="col">{t('staff.needs.category')}</th>
                      <th scope="col">{t('staff.needs.price')}</th>
                      <th scope="col">{t('staff.needs.funded')}</th>
                      <th scope="col">{t('cases.detail.status')}</th>
                      <th scope="col"><span className="sr-only">{t('purchases.action')}</span></th>
                    </tr>
                  </thead>
                  <tbody>
                    {list.map((need) => (
                      <tr key={need.id}>
                        <td style={{ whiteSpace: 'normal' }}>{need.description ?? '—'}</td>
                        <td>{need.category ?? '—'}</td>
                        <td><Money value={need.estimatedPrice} /></td>
                        <td><Money value={need.fundedAmount} /></td>
                        <td><StatusBadge status={need.status} /></td>
                        <td>
                          {canRequestPurchase(need) ? (
                            <Button size="sm" variant="secondary" disabled={busy || asking !== null} onClick={() => { setPurchase(null); setAsking(need) }}>{t('purchases.request')}</Button>
                          ) : hasPurchaseStarted(need) ? (
                            <span className="muted">{t('purchases.alreadyStarted')}</span>
                          ) : !isFundedNeed(need) ? (
                            <span className="muted">{t('purchases.notFunded')}</span>
                          ) : null}
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            )}
          </DataState>
        </section>
      )}
    </div>
  )
}
