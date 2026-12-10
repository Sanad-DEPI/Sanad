import { useState } from 'react'
import { Alert } from '../../components/Alert'
import { Button } from '../../components/Button'
import { ConfirmPanel } from '../../components/ConfirmPanel'
import { DataState } from '../../components/DataState'
import { StatusBadge } from '../../components/StatusBadge'
import { useTranslation } from '../../i18n/languageContext'
import { saveBlob } from '../../lib/download'
import { labelOr } from '../../lib/labels'
import { useAsync } from '../../lib/useAsync'
import { toApiError } from '../../services/errors'
import { listCaseDocuments, openDocumentFile, rejectDocument, verifyDocument } from '../../services/staffService'
import type { CaseDocument } from '../../types/beneficiary'

const isReviewable = (doc: CaseDocument) => {
  const status = (doc.status ?? 'pending').replace(/[\s_-]/g, '').toLowerCase()
  return status === 'draft' || status === 'pendingreview' || status === 'pending'
}

interface Props {
  caseId: string
  /** Lets the parent page react to the loaded list (for the unverified-documents hint). */
  onLoaded?: (docs: CaseDocument[]) => void
}

/** Reviewer view of a case's documents: open the file, verify it, or reject it with a mandatory reason. */
export function ReviewDocumentsPanel({ caseId, onLoaded }: Props) {
  const { t, formatDate } = useTranslation()
  const docs = useAsync(async () => {
    const list = await listCaseDocuments(caseId)
    onLoaded?.(list)
    return list
  }, [caseId])
  const [rejecting, setRejecting] = useState<CaseDocument | null>(null)
  const [busyId, setBusyId] = useState<string | null>(null)
  const [error, setError] = useState<string | null>(null)
  const [notice, setNotice] = useState<string | null>(null)

  async function run(id: string, action: () => Promise<unknown>, success: string) {
    if (busyId) return
    setBusyId(id)
    setError(null)
    setNotice(null)
    try {
      await action()
      setRejecting(null)
      setNotice(success)
      docs.reload()
    } catch (reason) {
      setError(toApiError(reason).message || t('common.loadFailed'))
    } finally {
      setBusyId(null)
    }
  }

  async function open(doc: CaseDocument) {
    setError(null)
    try {
      const { blob, filename } = await openDocumentFile(doc.id)
      saveBlob(blob, filename ?? doc.fileName ?? 'document')
    } catch (reason) {
      setError(toApiError(reason).message || t('common.loadFailed'))
    }
  }

  const typeLabel = (value: string | null) => labelOr(t, `documents.types.${value}`, value)

  return (
    <section className="card card--stack" aria-labelledby="review-docs-title">
      <h2 id="review-docs-title" className="card__title">{t('documents.title')}</h2>
      <p className="muted">{t('staff.documents.intro')}</p>
      {notice && <Alert variant="success">{notice}</Alert>}
      {error && <Alert variant="error">{error}</Alert>}
      {rejecting && (
        <ConfirmPanel
          title={t('staff.documents.rejectTitle', { type: typeLabel(rejecting.type) })}
          message={t('staff.documents.rejectMessage')}
          commentLabel={t('staff.documents.rejectReason')}
          confirmLabel={t('staff.documents.reject')}
          busy={busyId === rejecting.id}
          onConfirm={(reason) => void run(rejecting.id, () => rejectDocument(rejecting.id, reason), t('staff.documents.rejected'))}
          onCancel={() => setRejecting(null)}
        />
      )}
      <DataState state={docs} isEmpty={(list) => list.length === 0} emptyText={t('staff.documents.empty')}>
        {(list) => (
          <div className="table-wrap">
            <table className="table">
              <thead>
                <tr>
                  <th scope="col">{t('documents.type')}</th>
                  <th scope="col">{t('documents.status')}</th>
                  <th scope="col">{t('documents.uploadedOn')}</th>
                  <th scope="col">{t('documents.reason')}</th>
                  <th scope="col"><span className="sr-only">{t('staff.documents.actions')}</span></th>
                </tr>
              </thead>
              <tbody>
                {list.map((doc) => (
                  <tr key={doc.id}>
                    <td>{typeLabel(doc.type)}</td>
                    <td><StatusBadge status={doc.status ?? 'pending'} /></td>
                    <td>{doc.uploadedAtUtc ? formatDate(doc.uploadedAtUtc, { dateStyle: 'medium' }) : '—'}</td>
                    <td className="review-documents__reason">{doc.rejectionReason ?? '—'}</td>
                    <td>
                      <div className="filter-row review-documents__actions">
                        <Button size="sm" variant="secondary" onClick={() => void open(doc)}>{t('staff.documents.open')}</Button>
                        {isReviewable(doc) && (
                          <>
                            <Button
                              size="sm"
                              disabled={busyId !== null}
                              onClick={() => void run(doc.id, () => verifyDocument(doc.id), t('staff.documents.verified'))}
                            >
                              {busyId === doc.id ? t('staff.documents.working') : t('staff.documents.verify')}
                            </Button>
                            <Button size="sm" variant="accent" disabled={busyId !== null} onClick={() => setRejecting(doc)}>
                              {t('staff.documents.reject')}
                            </Button>
                          </>
                        )}
                      </div>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </DataState>
    </section>
  )
}
