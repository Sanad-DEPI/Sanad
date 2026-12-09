import { useTranslation } from '../../i18n/languageContext'
import { payoutStage, workflowSteps } from '../../lib/payout'

/** The approval chain with the payout's position marked. Off-path states (returned, failed) get their own note. */
export function PayoutWorkflow({ status }: { status: string | null }) {
  const { t } = useTranslation()
  const { index, flag } = payoutStage(status)
  return (
    <div className="card--stack">
      <ol className="workflow" aria-label={t('payouts.workflow.label')}>
        {workflowSteps.map((step, position) => {
          const state = index === null ? 'todo' : position < index ? 'done' : position === index ? (flag ? 'flagged' : 'current') : 'todo'
          return (
            <li key={step} className={`workflow__step workflow__step--${state}`} aria-current={state === 'current' ? 'step' : undefined}>
              {t(`payouts.workflow.${step}`)}
            </li>
          )
        })}
      </ol>
      {flag && <p className="muted">{t(`payouts.workflow.${flag}`)}</p>}
      {index === null && status && <p className="muted">{t('payouts.workflow.unknown', { status })}</p>}
    </div>
  )
}
