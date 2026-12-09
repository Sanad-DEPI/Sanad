import { useState } from 'react'
import { Alert } from '../../components/Alert'
import { Button } from '../../components/Button'
import { ConfirmPanel } from '../../components/ConfirmPanel'
import { useTranslation } from '../../i18n/languageContext'
import { reviewOutcomes, type ReviewOutcome, type RuleActions as Allowed } from '../../lib/ruleSet'
import { toApiError } from '../../services/errors'
import { activateRuleSet, approveRuleSet, reviewRuleSet } from '../../services/rulesService'

type Pending = 'approve' | 'activate' | ReviewOutcome | null

interface Props {
  ruleSetId: string
  allowed: Allowed
  onDone: () => void
}

/**
 * Workflow actions for one rule set. Each consequential action asks for confirmation and locks
 * while it runs; once an action succeeds the page reloads and the state decides what is offered
 * next, so the same action is not offered twice. Auditors only ever get the review actions.
 */
export function RuleActions({ ruleSetId, allowed, onDone }: Props) {
  const { t } = useTranslation()
  const [pending, setPending] = useState<Pending>(null)
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState<string | null>(null)
  const [notice, setNotice] = useState<string | null>(null)

  async function run(action: () => Promise<unknown>, done: string) {
    if (busy) return
    setBusy(true)
    setError(null)
    try {
      await action()
      setPending(null)
      setNotice(done)
      onDone()
    } catch (reason) {
      setError(toApiError(reason).message || t('common.loadFailed'))
    } finally {
      setBusy(false)
    }
  }

  if (!allowed.review && !allowed.approve && !allowed.activate) return null

  return (
    <section className="card card--stack" aria-labelledby="rule-actions">
      <h2 id="rule-actions" className="card__title">{t('rules.actions.title')}</h2>
      {notice && <Alert variant="success">{notice}</Alert>}
      {error && <Alert variant="error">{error}</Alert>}
      {allowed.approveWithoutReview && <Alert variant="info">{t('rules.actions.noReviewYet')}</Alert>}

      {pending === reviewOutcomes.approve && (
        <ConfirmPanel
          title={t('rules.review.approveTitle')}
          message={t('rules.review.approveMessage')}
          commentLabel={t('rules.review.optionalComment')}
          commentOptional
          confirmLabel={t('rules.review.approve')}
          busy={busy}
          onConfirm={(comment) => void run(() => reviewRuleSet(ruleSetId, reviewOutcomes.approve, comment), t('rules.review.done'))}
          onCancel={() => setPending(null)}
        />
      )}
      {pending === reviewOutcomes.reject && (
        <ConfirmPanel
          title={t('rules.review.rejectTitle')}
          message={t('rules.review.rejectMessage')}
          commentLabel={t('rules.review.rejectComment')}
          confirmLabel={t('rules.review.reject')}
          busy={busy}
          onConfirm={(comment) => void run(() => reviewRuleSet(ruleSetId, reviewOutcomes.reject, comment), t('rules.review.done'))}
          onCancel={() => setPending(null)}
        />
      )}
      {pending === 'approve' && (
        <ConfirmPanel
          title={t('rules.actions.approveTitle')}
          message={t('rules.actions.approveMessage')}
          confirmLabel={t('rules.actions.approve')}
          busy={busy}
          onConfirm={() => void run(() => approveRuleSet(ruleSetId), t('rules.actions.approved'))}
          onCancel={() => setPending(null)}
        />
      )}
      {pending === 'activate' && (
        <ConfirmPanel
          title={t('rules.actions.activateTitle')}
          message={t('rules.actions.activateMessage')}
          confirmLabel={t('rules.actions.activate')}
          busy={busy}
          onConfirm={() => void run(() => activateRuleSet(ruleSetId), t('rules.actions.activated'))}
          onCancel={() => setPending(null)}
        />
      )}

      {pending === null && (
        <div className="filter-row">
          {allowed.review && (
            <>
              <Button onClick={() => setPending(reviewOutcomes.approve)}>{t('rules.review.approve')}</Button>
              <Button variant="secondary" onClick={() => setPending(reviewOutcomes.reject)}>{t('rules.review.reject')}</Button>
            </>
          )}
          {allowed.approve && <Button onClick={() => setPending('approve')}>{t('rules.actions.approve')}</Button>}
          {allowed.activate && <Button variant="accent" onClick={() => setPending('activate')}>{t('rules.actions.activate')}</Button>}
        </div>
      )}
    </section>
  )
}
