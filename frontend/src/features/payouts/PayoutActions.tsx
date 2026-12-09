import { useState } from 'react'
import { Alert } from '../../components/Alert'
import { Button } from '../../components/Button'
import { ConfirmPanel } from '../../components/ConfirmPanel'
import { useTranslation } from '../../i18n/languageContext'
import { hasAnyPayoutAction, payoutActions, type PayoutRoles } from '../../lib/payout'
import { shortId } from '../../lib/shortId'
import { toApiError } from '../../services/errors'
import {
  approvePayoutAudit,
  authorizePayout,
  executePayout,
  failPayout,
  reconcilePayoutClosure,
  retryPayout,
  returnPayoutAudit,
} from '../../services/payoutService'
import type { Payout } from '../../types/payouts'

type Action = 'authorize' | 'approve' | 'return' | 'execute' | 'fail' | 'retry' | 'reconcile'

interface Props {
  payout: Payout
  roles: PayoutRoles
  /** Called after a successful action so the page reloads the payout from the server. */
  onDone: () => void
}

/**
 * Role actions for one payout. Only the actions the chain allows for this role and state are
 * offered. Each one asks for confirmation, locks while it runs, and after it succeeds the panel
 * stays hidden until the reloaded payout has a new state, so an action is never offered twice.
 */
export function PayoutActions({ payout, roles, onDone }: Props) {
  const { t, formatNumber } = useTranslation()
  const allowed = payoutActions(roles, payout)
  const stateKey = `${payout.status ?? ''}|${payout.closureReconciliationRequired}`
  const [pending, setPending] = useState<Action | null>(null)
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState<string | null>(null)
  const [notice, setNotice] = useState<string | null>(null)
  const [settled, setSettled] = useState(false)
  const [seenKey, setSeenKey] = useState(stateKey)

  // Once the reloaded payout has a different state, the lock is released so the next action can be offered.
  if (seenKey !== stateKey) {
    setSeenKey(stateKey)
    setSettled(false)
  }

  async function run(action: () => Promise<unknown>, done: string) {
    if (busy) return
    setBusy(true)
    setError(null)
    setNotice(null)
    try {
      await action()
      setPending(null)
      setNotice(done)
      setSettled(true)
      onDone()
    } catch (reason) {
      setError(toApiError(reason).message || t('common.loadFailed'))
    } finally {
      setBusy(false)
    }
  }

  if (settled) {
    return (
      <section className="card card--stack" aria-labelledby="payout-actions">
        <h2 id="payout-actions" className="card__title">{t('payouts.actions.title')}</h2>
        {notice && <Alert variant="success">{notice}</Alert>}
        <p className="muted">{t('payouts.actions.refreshing')}</p>
        <div><Button variant="secondary" size="sm" onClick={onDone}>{t('payouts.actions.refresh')}</Button></div>
      </section>
    )
  }

  if (!hasAnyPayoutAction(allowed)) {
    return (
      <section className="card card--stack" aria-labelledby="payout-actions">
        <h2 id="payout-actions" className="card__title">{t('payouts.actions.title')}</h2>
        {notice && <Alert variant="success">{notice}</Alert>}
        <p className="muted">{t('payouts.actions.none')}</p>
      </section>
    )
  }

  const amount = payout.amount === null ? '—' : `${formatNumber(payout.amount, { minimumFractionDigits: 0, maximumFractionDigits: 2 })} ${payout.currency && payout.currency.toUpperCase() !== 'EGP' ? payout.currency : t('currency.egp')}`
  const caseId = payout.caseId ? shortId(payout.caseId) : '—'
  const params = { caseId, amount }
  const cancel = () => setPending(null)

  return (
    <section className="card card--stack" aria-labelledby="payout-actions">
      <h2 id="payout-actions" className="card__title">{t('payouts.actions.title')}</h2>
      {notice && <Alert variant="success">{notice}</Alert>}
      {error && <Alert variant="error">{error}</Alert>}

      {pending === 'authorize' && (
        <ConfirmPanel title={t('payouts.authorize.title')} message={t('payouts.authorize.message', params)} confirmLabel={t('payouts.authorize.confirm')} commentLabel={t('payouts.optionalComment')} commentOptional busy={busy} onConfirm={(comment) => void run(() => authorizePayout(payout.id, comment), t('payouts.authorize.done'))} onCancel={cancel} />
      )}
      {pending === 'approve' && (
        <ConfirmPanel title={t('payouts.approve.title')} message={t('payouts.approve.message', params)} confirmLabel={t('payouts.approve.confirm')} commentLabel={t('payouts.optionalComment')} commentOptional busy={busy} onConfirm={(comment) => void run(() => approvePayoutAudit(payout.id, comment), t('payouts.approve.done'))} onCancel={cancel} />
      )}
      {pending === 'return' && (
        <ConfirmPanel title={t('payouts.return.title')} message={t('payouts.return.message', params)} confirmLabel={t('payouts.return.confirm')} commentLabel={t('payouts.return.reason')} busy={busy} onConfirm={(comment) => void run(() => returnPayoutAudit(payout.id, comment), t('payouts.return.done'))} onCancel={cancel} />
      )}
      {pending === 'execute' && (
        <ConfirmPanel title={t('payouts.execute.title')} message={t('payouts.execute.message', params)} confirmLabel={t('payouts.execute.confirm')} commentLabel={t('payouts.execute.reference')} busy={busy} onConfirm={(reference) => void run(() => executePayout(payout.id, reference), t('payouts.execute.done'))} onCancel={cancel} />
      )}
      {pending === 'fail' && (
        <ConfirmPanel title={t('payouts.fail.title')} message={t('payouts.fail.message', params)} confirmLabel={t('payouts.fail.confirm')} busy={busy} onConfirm={() => void run(() => failPayout(payout.id), t('payouts.fail.done'))} onCancel={cancel} />
      )}
      {pending === 'retry' && (
        <ConfirmPanel title={t('payouts.retry.title')} message={t('payouts.retry.message', params)} confirmLabel={t('payouts.retry.confirm')} busy={busy} onConfirm={() => void run(() => retryPayout(payout.id), t('payouts.retry.done'))} onCancel={cancel} />
      )}
      {pending === 'reconcile' && (
        <ConfirmPanel title={t('payouts.reconcile.title')} message={t('payouts.reconcile.message')} confirmLabel={t('payouts.reconcile.confirm')} busy={busy} onConfirm={() => void run(() => reconcilePayoutClosure(payout.id), t('payouts.reconcile.done'))} onCancel={cancel} />
      )}

      {pending === null && (
        <div className="filter-row">
          {allowed.authorize && <Button onClick={() => setPending('authorize')}>{t('payouts.authorize.start')}</Button>}
          {allowed.auditApprove && <Button onClick={() => setPending('approve')}>{t('payouts.approve.start')}</Button>}
          {allowed.auditReturn && <Button variant="secondary" onClick={() => setPending('return')}>{t('payouts.return.start')}</Button>}
          {allowed.execute && <Button onClick={() => setPending('execute')}>{t('payouts.execute.start')}</Button>}
          {allowed.fail && <Button variant="secondary" onClick={() => setPending('fail')}>{t('payouts.fail.start')}</Button>}
          {allowed.retry && <Button onClick={() => setPending('retry')}>{t('payouts.retry.start')}</Button>}
          {allowed.reconcile && <Button variant="secondary" onClick={() => setPending('reconcile')}>{t('payouts.reconcile.start')}</Button>}
        </div>
      )}
      {allowed.reconcile && pending === null && <p className="muted">{t('payouts.reconcile.hint')}</p>}
    </section>
  )
}
