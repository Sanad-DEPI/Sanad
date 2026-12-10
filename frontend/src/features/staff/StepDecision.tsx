import { useState } from 'react'
import { Alert } from '../../components/Alert'
import { Button } from '../../components/Button'
import { ConfirmPanel } from '../../components/ConfirmPanel'
import { StatusBadge } from '../../components/StatusBadge'
import { useTranslation } from '../../i18n/languageContext'
import { approvalDecisions, approvalSteps, canRecordStep, recordedDecision, type ApprovalDecision, type ApprovalStep } from '../../lib/approval'
import { labelOr } from '../../lib/labels'
import { recordApproval } from '../../services/staffService'
import { toApiError } from '../../services/errors'
import type { CaseApproval } from '../../types/beneficiary'

interface Props {
  caseId: string
  status: string | null
  approvals: CaseApproval[]
  step: ApprovalStep
  /** Shown above the buttons, for example a note about unverified documents. */
  hint?: string
  canApprove?: boolean
  approveDisabledReason?: string
  onRecorded: () => void
}

/**
 * Records one ordered approval step (POST /cases/{id}/approvals). Approve and reject both ask for
 * confirmation; rejecting needs a comment. The buttons lock while the request runs, and disappear
 * once the step has a decision, so the same decision cannot be sent twice from this page.
 */
export function StepDecision({
  caseId,
  status,
  approvals,
  step,
  hint,
  canApprove = true,
  approveDisabledReason,
  onRecorded,
}: Props) {
  const { t } = useTranslation()
  const [pending, setPending] = useState<ApprovalDecision | null>(null)
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState<string | null>(null)

  const stepLabel = labelOr(t, `cases.detail.steps.${step}`, step)
  const existing = recordedDecision(approvals, step)

  async function confirm(decision: ApprovalDecision, comment: string) {
    if (busy || (decision === approvalDecisions.approve && !canApprove)) return
    setBusy(true)
    setError(null)
    try {
      await recordApproval(caseId, step, decision, comment)
      setPending(null)
      onRecorded()
    } catch (reason) {
      const message = toApiError(reason).message
      const missingRequiredDocuments =
        step === approvalSteps.documentVerification &&
        message.startsWith('Required documents must be verified before document approval:')
      setError(
        missingRequiredDocuments
          ? t('staff.review.documentsMustBeVerified')
          : message || t('common.loadFailed'),
      )
    } finally {
      setBusy(false)
    }
  }

  return (
    <section className="card card--stack" aria-labelledby="step-title">
      <h2 id="step-title" className="card__title">{t('staff.step.title', { step: stepLabel })}</h2>
      {existing !== null ? (
        <p>
          {t('staff.step.recorded')} <StatusBadge status={existing} />
        </p>
      ) : !canRecordStep(status, approvals, step) ? (
        <p className="muted">{t('staff.step.notAvailable')}</p>
      ) : (
        <>
          <p className="muted">{t('staff.step.intro')}</p>
          {hint && <Alert variant="info">{hint}</Alert>}
          {!canApprove && approveDisabledReason && <Alert variant="info">{approveDisabledReason}</Alert>}
          {error && <Alert variant="error">{error}</Alert>}
          {pending === approvalDecisions.approve && (
            <ConfirmPanel
              title={t('staff.step.approveTitle', { step: stepLabel })}
              message={t('staff.step.approveMessage')}
              commentLabel={t('staff.step.optionalComment')}
              commentOptional
              confirmLabel={t('staff.step.approve')}
              busy={busy}
              onConfirm={(comment) => void confirm(approvalDecisions.approve, comment)}
              onCancel={() => setPending(null)}
            />
          )}
          {pending === approvalDecisions.reject && (
            <ConfirmPanel
              title={t('staff.step.rejectTitle', { step: stepLabel })}
              message={t('staff.step.rejectMessage')}
              commentLabel={t('staff.step.rejectComment')}
              confirmLabel={t('staff.step.reject')}
              busy={busy}
              onConfirm={(comment) => void confirm(approvalDecisions.reject, comment)}
              onCancel={() => setPending(null)}
            />
          )}
          {pending === null && (
            <div className="filter-row">
              <Button disabled={!canApprove} onClick={() => setPending(approvalDecisions.approve)}>{t('staff.step.approve')}</Button>
              <Button variant="secondary" onClick={() => setPending(approvalDecisions.reject)}>{t('staff.step.reject')}</Button>
            </div>
          )}
        </>
      )}
    </section>
  )
}
