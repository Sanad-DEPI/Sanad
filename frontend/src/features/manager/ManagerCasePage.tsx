import { Link, useParams } from 'react-router-dom'
import { DataState } from '../../components/DataState'
import { PageHeader } from '../../components/PageHeader'
import { StatusBadge } from '../../components/StatusBadge'
import { useTranslation } from '../../i18n/languageContext'
import { approvalSteps } from '../../lib/approval'
import { shortId } from '../../lib/shortId'
import { surveyFields } from '../../lib/survey'
import { useAsync } from '../../lib/useAsync'
import { getStaffCase } from '../../services/staffService'
import { CaseHistory } from '../beneficiary/CaseHistory'
import { SurveySummary } from '../beneficiary/SurveySummary'
import { StepDecision } from '../staff/StepDecision'
import { ScorePanel } from './ScorePanel'

/**
 * Manager's case decision page: case details, the calculated score as a recommendation, and the
 * Eligibility step. The survey is shown only when the API actually returns one for this role.
 */
export function ManagerCasePage() {
  const { caseId = '' } = useParams()
  const { t, formatDate } = useTranslation()
  const state = useAsync(() => getStaffCase(caseId), [caseId])

  return (
    <div className="page">
      <PageHeader title={t('manager.case.title')} actions={
          <>
            <Link to={`/manager/needs?caseId=${caseId}`}>{t('manager.case.needsLink')}</Link>
            <Link to="/manager/cases">{t('common.back')}</Link>
          </>
        } />
      <DataState state={state}>
        {(item) => {
          const hasSurvey = surveyFields.some((field) => item.survey[field.name] !== '')
          return (
            <>
              <section className="card card--stack" aria-labelledby="manager-case-summary">
                <h2 id="manager-case-summary" className="card__title sr-only">{t('manager.case.title')}</h2>
                <dl className="detail-list">
                  <dt>{t('staff.queue.case')}</dt>
                  <dd className="monospace">{shortId(item.id)}</dd>
                  <dt>{t('cases.detail.status')}</dt>
                  <dd><StatusBadge status={item.status} /></dd>
                  <dt>{t('cases.detail.submitted')}</dt>
                  <dd>{item.submittedAtUtc ? formatDate(item.submittedAtUtc, { dateStyle: 'medium' }) : '—'}</dd>
                  {item.statusNote && (<><dt>{t('cases.detail.note')}</dt><dd>{item.statusNote}</dd></>)}
                </dl>
              </section>

              {hasSurvey && (
                <section className="card card--stack" aria-labelledby="manager-survey">
                  <h2 id="manager-survey" className="card__title">{t('cases.detail.survey')}</h2>
                  <SurveySummary values={item.survey} />
                </section>
              )}

              <ScorePanel caseId={item.id} />

              <StepDecision
                caseId={item.id}
                status={item.status}
                approvals={item.approvals}
                step={approvalSteps.eligibility}
                hint={t('manager.case.scoreIsAdvice')}
                onRecorded={state.reload}
              />
              <CaseHistory history={item.history} approvals={item.approvals} />
            </>
          )
        }}
      </DataState>
    </div>
  )
}
