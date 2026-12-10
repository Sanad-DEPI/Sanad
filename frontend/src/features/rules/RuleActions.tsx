import { useState } from 'react'
import { Alert } from '../../components/Alert'
import { Button } from '../../components/Button'
import { ConfirmPanel } from '../../components/ConfirmPanel'
import { useTranslation } from '../../i18n/languageContext'
import { reviewOutcomes, type ReviewOutcome, type RuleActions as Allowed } from '../../lib/ruleSet'
import { toApiError } from '../../services/errors'
import { reviewRuleSet } from '../../services/rulesService'

type Pending = ReviewOutcome | null

interface Props {
  ruleSetId: string
  allowed: Allowed
  onDone: () => void
}

/**
 * Auditor review actions. Approval activates the new version and replaces the previous active one.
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

  if (!allowed.review) return null

  return (
    <section className="card card--stack" aria-labelledby="rule-actions">
      <h2 id="rule-actions" className="card__title">{t('rules.actions.title')}</h2>
      {notice && <Alert variant="success">{notice}</Alert>}
      {error && <Alert variant="error">{error}</Alert>}
      {pending === reviewOutcomes.approve && (
        <ConfirmPanel
          title={t('rules.review.approveTitle')}
          message={t('rules.review.approveMessage')}
          commentLabel={t('rules.review.comment')}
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
      {pending === null && (
        <div className="filter-row">
          {allowed.review && <Button onClick={() => setPending(reviewOutcomes.approve)}>{t('rules.review.approve')}</Button>}
          {allowed.reject && <Button variant="secondary" onClick={() => setPending(reviewOutcomes.reject)}>{t('rules.review.reject')}</Button>}
        </div>
      )}
    </section>
  )
}
