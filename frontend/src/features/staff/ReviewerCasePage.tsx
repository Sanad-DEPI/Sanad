import { useState } from 'react'
import { Link, useParams } from 'react-router-dom'
import { Alert } from '../../components/Alert'
import { DataState } from '../../components/DataState'
import { PageHeader } from '../../components/PageHeader'
import { StatusBadge } from '../../components/StatusBadge'
import { useTranslation } from '../../i18n/languageContext'
import { approvalSteps, unresolvedCount } from '../../lib/approval'
import { shortId } from '../../lib/shortId'
import { useAsync } from '../../lib/useAsync'
import { getStaffCase } from '../../services/staffService'
import type { CaseDocument } from '../../types/beneficiary'
import { CaseHistory } from '../beneficiary/CaseHistory'
import { ReviewDocumentsPanel } from './ReviewDocumentsPanel'
import { ReviewerNeedsPanel } from './ReviewerNeedsPanel'
import { StepDecision } from './StepDecision'

/**
 * Document Reviewer's case page. It never renders the survey: the reviewer's projection carries none,
 * and the page does not assume any survey or identity field exists.
 */
export function ReviewerCasePage() {
  const { caseId = '' } = useParams()
  const { t, formatDate } = useTranslation()
  const state = useAsync(() => getStaffCase(caseId), [caseId])
  const [docs, setDocs] = useState<CaseDocument[] | null>(null)
  const open = docs ? unresolvedCount(docs) : 0
  const canApproveDocuments = docs !== null && docs.length > 0 && open === 0

  return (
    <div className="page">
      <PageHeader title={t('staff.review.title')} actions={<Link to="/reviewer/cases">{t('common.back')}</Link>} />
      <DataState state={state}>
        {(item) => {
          const waitingForFieldApproval =
            item.status?.replace(/[\s_-]/g, '').toLowerCase() === 'pendingreview' &&
            item.fieldAssessmentApproved !== true

          return (
            <>
              {waitingForFieldApproval && <Alert variant="info">{t('staff.review.awaitingFieldAssessment')}</Alert>}
              <section className="card card--stack" aria-labelledby="review-summary">
                <h2 id="review-summary" className="card__title sr-only">{t('staff.review.title')}</h2>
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

              <ReviewDocumentsPanel caseId={item.id} onLoaded={setDocs} />
              <ReviewerNeedsPanel caseId={item.id} canRecord={(item.status ?? '').toLowerCase() === 'pendingreview'} />
              {!waitingForFieldApproval && (
                <StepDecision
                  caseId={item.id}
                  status={item.status}
                  approvals={item.approvals}
                  step={approvalSteps.documentVerification}
                  hint={docs !== null && open > 0 ? t('staff.review.unverified', { count: open }) : undefined}
                  canApprove={canApproveDocuments}
                  approveDisabledReason={
                    canApproveDocuments
                      ? undefined
                      : docs === null
                        ? t('staff.review.documentsLoading')
                        : t('staff.review.documentsMustBeVerified')
                  }
                  onRecorded={state.reload}
                />
              )}
              <CaseHistory history={item.history} approvals={item.approvals} />
            </>
          )
        }}
      </DataState>
    </div>
  )
}
