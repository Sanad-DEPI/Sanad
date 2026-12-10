import { useState } from 'react'
import { Link, useParams } from 'react-router-dom'
import { Alert } from '../../components/Alert'
import { Button } from '../../components/Button'
import { ConfirmPanel } from '../../components/ConfirmPanel'
import { DataState } from '../../components/DataState'
import { PageHeader } from '../../components/PageHeader'
import { StatusBadge } from '../../components/StatusBadge'
import { useTranslation } from '../../i18n/languageContext'
import { canEditSurvey, canReturnToDraft, canSubmitCase, canWithdrawCase } from '../../lib/caseRules'
import { useAsync } from '../../lib/useAsync'
import { getCase, returnCaseToDraft, submitCase, updateSurvey, withdrawCase } from '../../services/beneficiaryService'
import { toApiError } from '../../services/errors'
import type { CaseDetail } from '../../types/beneficiary'
import { CaseHistory } from './CaseHistory'
import { DocumentsPanel } from './DocumentsPanel'
import { SurveyForm } from './SurveyForm'
import { SurveySummary } from './SurveySummary'

type Pending = 'submit' | 'withdraw' | null

export function CaseDetailPage() {
  const { caseId = '' } = useParams()
  const { t, formatDate } = useTranslation()
  const state = useAsync(() => getCase(caseId), [caseId])
  const [confirming, setConfirming] = useState<Pending>(null)
  const [busy, setBusy] = useState(false)
  const [notice, setNotice] = useState<string | null>(null)
  const [actionError, setActionError] = useState<string | null>(null)

  async function run(action: () => Promise<CaseDetail>, success: string) {
    if (busy) return
    setBusy(true)
    setNotice(null)
    setActionError(null)
    try {
      await action()
      setConfirming(null)
      setNotice(success)
      state.reload()
    } catch (error) {
      const message = toApiError(error).message
      setActionError(
        message === 'Required documents must be uploaded before case submission.'
          ? t('cases.detail.requiredDocumentsMissing')
          : message || t('common.loadFailed'),
      )
    } finally {
      setBusy(false)
    }
  }

  return (
    <div className="page">
      <PageHeader title={t('cases.detail.title')} actions={<Link to="/beneficiary/cases">{t('common.back')}</Link>} />
      {notice && <Alert variant="success">{notice}</Alert>}
      {actionError && <Alert variant="error">{actionError}</Alert>}
      <DataState state={state}>
        {(item) => (
          <>
            <section className="card card--stack" aria-labelledby="case-summary">
              <h2 id="case-summary" className="card__title sr-only">{t('cases.detail.title')}</h2>
              <dl className="detail-list">
                <dt>{t('cases.detail.status')}</dt>
                <dd><StatusBadge status={item.status} /></dd>
                <dt>{t('cases.detail.created')}</dt>
                <dd>{item.createdAtUtc ? formatDate(item.createdAtUtc, { dateStyle: 'medium' }) : '—'}</dd>
                <dt>{t('cases.detail.submitted')}</dt>
                <dd>{item.submittedAtUtc ? formatDate(item.submittedAtUtc, { dateStyle: 'medium' }) : t('cases.list.notSubmitted')}</dd>
                {item.statusNote && (<><dt>{t('cases.detail.note')}</dt><dd>{item.statusNote}</dd></>)}
              </dl>

              {confirming === 'submit' && (
                <ConfirmPanel
                  title={t('cases.detail.submitConfirmTitle')}
                  message={t('cases.detail.submitHint')}
                  confirmLabel={busy ? t('cases.detail.submitting') : t('cases.detail.submitConfirm')}
                  busy={busy}
                  onConfirm={() => void run(() => submitCase(item.id), t('cases.detail.submitted_ok'))}
                  onCancel={() => setConfirming(null)}
                />
              )}
              {confirming === 'withdraw' && (
                <ConfirmPanel
                  title={t('cases.detail.withdrawTitle')}
                  message={t('cases.detail.withdrawMessage')}
                  commentLabel={t('cases.detail.withdrawComment')}
                  confirmLabel={t('cases.detail.withdrawConfirm')}
                  busy={busy}
                  onConfirm={(comment) => void run(() => withdrawCase(item.id, comment), t('cases.detail.withdrawn'))}
                  onCancel={() => setConfirming(null)}
                />
              )}
              {!confirming && (
                <div className="filter-row">
                  {canSubmitCase(item.status) && <Button onClick={() => setConfirming('submit')} disabled={busy}>{t('cases.detail.submit')}</Button>}
                  {canReturnToDraft(item.status) && (
                    <Button variant="accent" disabled={busy} onClick={() => void run(() => returnCaseToDraft(item.id), t('cases.detail.returned'))}>
                      {busy ? t('cases.detail.returning') : t('cases.detail.returnToDraft')}
                    </Button>
                  )}
                  {canWithdrawCase(item.status) && <Button variant="secondary" onClick={() => setConfirming('withdraw')} disabled={busy}>{t('cases.detail.withdraw')}</Button>}
                </div>
              )}
            </section>

            <section aria-labelledby="survey-title" className="page">
              <h2 id="survey-title" className="card__title">{t('cases.detail.survey')}</h2>
              {canEditSurvey(item.status) ? (
                <>
                  <p className="muted">{t('cases.detail.surveyEditable')}</p>
                  <SurveyForm
                    initial={item.survey}
                    submitLabel={t('cases.detail.saveSurvey')}
                    busyLabel={t('cases.detail.savingSurvey')}
                    onSubmit={async (values) => {
                      await updateSurvey(item.id, values)
                      setNotice(t('cases.detail.surveySaved'))
                      state.reload()
                    }}
                  />
                </>
              ) : (
                <div className="card card--stack">
                  <p className="muted">{t('cases.detail.surveyLocked')}</p>
                  <SurveySummary values={item.survey} />
                </div>
              )}
            </section>

            <DocumentsPanel caseId={item.id} canEditDocuments={item.status?.toLowerCase() === 'draft'} />
            <CaseHistory history={item.history} approvals={item.approvals} />
          </>
        )}
      </DataState>
    </div>
  )
}
