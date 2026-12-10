import { useState } from 'react'
import { Link, useParams } from 'react-router-dom'
import { Alert } from '../../components/Alert'
import { DataState } from '../../components/DataState'
import { PageHeader } from '../../components/PageHeader'
import { StatusBadge } from '../../components/StatusBadge'
import { useTranslation } from '../../i18n/languageContext'
import { approvalSteps, canFieldOfficerEditSurvey } from '../../lib/approval'
import { shortId } from '../../lib/shortId'
import { useAsync } from '../../lib/useAsync'
import { getStaffCase, updateSurveyAsOfficer } from '../../services/staffService'
import { CaseHistory } from '../beneficiary/CaseHistory'
import { SurveyForm } from '../beneficiary/SurveyForm'
import { SurveySummary } from '../beneficiary/SurveySummary'
import { StepDecision } from './StepDecision'

/** Field Officer's assessment page: update the survey after the visit, then record the FieldAssessment step. */
export function FieldCasePage() {
  const { caseId = '' } = useParams()
  const { t, formatDate } = useTranslation()
  const state = useAsync(() => getStaffCase(caseId), [caseId])
  const [notice, setNotice] = useState<string | null>(null)

  return (
    <div className="page">
      <PageHeader
        title={t('staff.field.title')}
        actions={
          <>
            <Link className="button button--secondary" to={`/field-officer/cases/${caseId}/needs`}>{t('staff.field.needsLink')}</Link>
            <Link to="/field-officer/cases">{t('common.back')}</Link>
          </>
        }
      />
      {notice && <Alert variant="success">{notice}</Alert>}
      <DataState state={state}>
        {(item) => {
          const editable = canFieldOfficerEditSurvey(item.status, item.approvals)
          return (
            <>
              <section className="card card--stack" aria-labelledby="field-summary">
                <h2 id="field-summary" className="card__title sr-only">{t('staff.field.title')}</h2>
                <dl className="detail-list">
                  <dt>{t('staff.queue.case')}</dt>
                  <dd className="monospace">{shortId(item.id)}</dd>
                  <dt>{t('cases.detail.status')}</dt>
                  <dd><StatusBadge status={item.status} /></dd>
                  <dt>{t('cases.detail.submitted')}</dt>
                  <dd>{item.submittedAtUtc ? formatDate(item.submittedAtUtc, { dateStyle: 'medium' }) : '—'}</dd>
                </dl>
              </section>

              <section aria-labelledby="field-survey" className="field-case__survey">
                <div className="field-case__survey-heading">
                  <h2 id="field-survey" className="card__title">{t('cases.detail.survey')}</h2>
                  {editable && <p className="muted">{t('staff.field.surveyEditable')}</p>}
                </div>
                {editable ? (
                  <SurveyForm
                    initial={item.survey}
                    submitLabel={t('staff.field.saveSurvey')}
                    busyLabel={t('cases.detail.savingSurvey')}
                    onSubmit={async (values) => {
                      await updateSurveyAsOfficer(item.id, values)
                      setNotice(t('cases.detail.surveySaved'))
                      state.reload()
                    }}
                  />
                ) : (
                  <div className="card card--stack">
                    <p className="muted">{t('staff.field.surveyLocked')}</p>
                    <SurveySummary values={item.survey} />
                  </div>
                )}
              </section>

              <StepDecision
                caseId={item.id}
                status={item.status}
                approvals={item.approvals}
                step={approvalSteps.fieldAssessment}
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
