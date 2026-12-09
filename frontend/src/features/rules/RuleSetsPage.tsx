import { Link } from 'react-router-dom'
import { DataState } from '../../components/DataState'
import { PageHeader } from '../../components/PageHeader'
import { StatusBadge } from '../../components/StatusBadge'
import { useTranslation } from '../../i18n/languageContext'
import { useAsync } from '../../lib/useAsync'
import { getActiveRuleSet, listRuleSets } from '../../services/rulesService'
import { AppRoles } from '../../types/roles'
import { useAuth } from '../auth/authContext'
import { RuleParams } from './RuleParams'
import { useRuleTitle } from './useRuleTitle'

/** Scoring rule sets: the active one on top, then every set with its state. Managers can start a draft. */
export function RuleSetsPage() {
  const { t } = useTranslation()
  const { hasRole } = useAuth()
  const isManager = hasRole(AppRoles.Manager)
  const title = useRuleTitle()
  const list = useAsync(listRuleSets, [])
  const active = useAsync(getActiveRuleSet, [])

  return (
    <div className="page">
      <PageHeader
        title={t('rules.title')}
        intro={isManager ? t('rules.intro.manager') : t('rules.intro.auditor')}
        actions={isManager ? <Link className="button button--primary" to="/scoring-rules/new">{t('rules.new')}</Link> : undefined}
      />
      <p className="muted">{t('rules.workflow')}</p>

      <section className="card card--stack" aria-labelledby="active-rules">
        <h2 id="active-rules" className="card__title">{t('rules.active.title')}</h2>
        <DataState state={active}>
          {({ ruleSet: set }) =>
            set === null ? (
              <p className="muted">{t('rules.active.none')}</p>
            ) : (
              <>
                <p>
                  <Link to={`/scoring-rules/${set.id}`}>{title(set)}</Link> <StatusBadge status={set.status} />
                </p>
                <RuleParams set={set} />
              </>
            )
          }
        </DataState>
      </section>

      <section className="card card--stack" aria-labelledby="all-rules">
        <h2 id="all-rules" className="card__title">{t('rules.list.title')}</h2>
        <DataState state={list} isEmpty={(sets) => sets.length === 0} emptyText={t('rules.list.empty')}>
          {(sets) => (
            <div className="table-wrap">
              <table className="table">
                <thead>
                  <tr>
                    <th scope="col">{t('rules.list.name')}</th>
                    <th scope="col">{t('cases.detail.status')}</th>
                    <th scope="col">{t('rules.list.review')}</th>
                  </tr>
                </thead>
                <tbody>
                  {sets.map((set) => (
                    <tr key={set.id}>
                      <td><Link to={`/scoring-rules/${set.id}`}>{title(set)}</Link></td>
                      <td><StatusBadge status={set.status} /></td>
                      <td>{set.reviewOutcome ? <StatusBadge status={set.reviewOutcome} /> : <span className="muted">{t('rules.notReviewed')}</span>}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}
        </DataState>
      </section>
    </div>
  )
}

