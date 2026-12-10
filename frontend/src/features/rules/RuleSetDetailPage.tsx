import { Link, useParams } from 'react-router-dom'
import { Alert } from '../../components/Alert'
import { DataState } from '../../components/DataState'
import { PageHeader } from '../../components/PageHeader'
import { StatusBadge } from '../../components/StatusBadge'
import { useTranslation } from '../../i18n/languageContext'
import { ruleActions } from '../../lib/ruleSet'
import { useAsync } from '../../lib/useAsync'
import { findRuleSet } from '../../services/rulesService'
import { AppRoles } from '../../types/roles'
import { useAuth } from '../auth/authContext'
import { useFieldDisplay } from '../staff/fieldDisplay'
import { RuleActions } from './RuleActions'
import { RuleParams } from './RuleParams'
import { useRuleTitle } from './useRuleTitle'

/** One rule set: parameters, its state and review history as returned, and the actions this role may take. */
export function RuleSetDetailPage() {
  const { ruleSetId = '' } = useParams()
  const { t } = useTranslation()
  const { hasRole } = useAuth()
  const { label, value } = useFieldDisplay()
  const title = useRuleTitle()
  const state = useAsync(() => findRuleSet(ruleSetId), [ruleSetId])
  const role = hasRole(AppRoles.Manager) ? 'Manager' : 'Auditor'

  return (
    <div className="page">
      <PageHeader title={t('rules.detail.title')} actions={<Link to="/scoring-rules">{t('rules.detail.back')}</Link>} />
      <DataState state={state}>
        {({ ruleSet: set }) => {
          if (set === null) return <p className="muted state-block">{t('rules.detail.notFound')}</p>
          const allowed = ruleActions(role, set)
          return (
            <>
              <section className="card card--stack" aria-labelledby="rule-summary">
                <h2 id="rule-summary" className="card__title">{title(set)}</h2>
                <dl className="detail-list">
                  <dt>{t('cases.detail.status')}</dt>
                  <dd><StatusBadge status={set.status} /></dd>
                  <dt>{t('rules.list.review')}</dt>
                  <dd>{set.reviewOutcome ? <StatusBadge status={set.reviewOutcome} /> : t('rules.notReviewed')}</dd>
                  {set.reviewComment && (<><dt>{t('rules.detail.reviewComment')}</dt><dd>{set.reviewComment}</dd></>)}
                  {set.extras.map((field) => (
                    <div key={field.key} style={{ display: 'contents' }}>
                      <dt>{label(field.key)}</dt>
                      <dd>{value(field.value)}</dd>
                    </div>
                  ))}
                </dl>
                {set.status === 'NeedsGovernance' && (
                  <Alert variant="info">{t('rules.detail.needsGovernance')}</Alert>
                )}
                {allowed.edit && <div><Link className="button button--secondary" to={`/scoring-rules/${set.id}/edit`}>{t('rules.detail.edit')}</Link></div>}
              </section>
              <section className="card card--stack" aria-labelledby="rule-params">
                <h2 id="rule-params" className="card__title">{t('rules.detail.params')}</h2>
                <RuleParams set={set} />
              </section>
              <RuleActions ruleSetId={set.id} allowed={allowed} onDone={state.reload} />
            </>
          )
        }}
      </DataState>
    </div>
  )
}
