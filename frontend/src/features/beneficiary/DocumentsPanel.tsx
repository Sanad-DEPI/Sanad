import { useRef, useState, type FormEvent } from 'react'
import { Alert } from '../../components/Alert'
import { Button } from '../../components/Button'
import { DataState } from '../../components/DataState'
import { SelectField } from '../../components/SelectField'
import { StatusBadge } from '../../components/StatusBadge'
import { useTranslation } from '../../i18n/languageContext'
import { labelOr } from '../../lib/labels'
import { saveBlob } from '../../lib/download'
import { useAsync } from '../../lib/useAsync'
import { validateUpload } from '../../lib/uploadRules'
import { acceptedUploadTypes, documentTypes, downloadDocument, getMyFamily, listDocuments, uploadDocument, type DocumentType } from '../../services/beneficiaryService'
import { toApiError } from '../../services/errors'
import type { CaseDocument } from '../../types/beneficiary'

interface Props {
  caseId: string
  /** False once the case is withdrawn: documents stay visible but cannot be added. */
  canUpload: boolean
}

export function DocumentsPanel({ caseId, canUpload }: Props) {
  const { t, formatDate } = useTranslation()
  const docs = useAsync(() => listDocuments(caseId), [caseId])
  // Family members only feed the optional "applies to" choice, so a failure here is ignored.
  const family = useAsync(() => getMyFamily().catch(() => null), [])
  const members = family.data?.members ?? []

  const [type, setType] = useState('')
  const [memberId, setMemberId] = useState('')
  const [file, setFile] = useState<File | null>(null)
  const [replacing, setReplacing] = useState<CaseDocument | null>(null)
  const [error, setError] = useState<string | null>(null)
  const [done, setDone] = useState(false)
  const [uploading, setUploading] = useState(false)
  const [downloadError, setDownloadError] = useState<string | null>(null)
  const fileInput = useRef<HTMLInputElement>(null)

  function startReplace(doc: CaseDocument) {
    setReplacing(doc)
    setType(doc.type ?? '')
    setMemberId(doc.familyMemberId ?? '')
    setDone(false)
    setError(null)
    fileInput.current?.focus()
  }

  function resetForm() {
    setReplacing(null)
    setType('')
    setMemberId('')
    setFile(null)
    if (fileInput.current) fileInput.current.value = ''
  }

  async function handleUpload(event: FormEvent) {
    event.preventDefault()
    if (uploading) return
    setDone(false)
    const problem = validateUpload(type, file)
    if (problem) {
      setError(t(`documents.errors.${problem}`))
      return
    }
    setError(null)
    setUploading(true)
    try {
      await uploadDocument(caseId, {
        type: type as DocumentType,
        file: file as File,
        familyMemberId: memberId || undefined,
        replacesDocumentId: replacing?.id,
      })
      resetForm()
      setDone(true)
      docs.reload()
    } catch (reason) {
      setError(toApiError(reason).message || t('common.loadFailed'))
    } finally {
      setUploading(false)
    }
  }

  async function handleDownload(doc: CaseDocument) {
    setDownloadError(null)
    try {
      const { blob, filename } = await downloadDocument(doc.id)
      saveBlob(blob, filename ?? doc.fileName ?? 'document')
    } catch (reason) {
      setDownloadError(toApiError(reason).message || t('common.loadFailed'))
    }
  }

  const typeLabel = (value: string | null) => labelOr(t, `documents.types.${value}`, value)

  return (
    <section className="card card--stack" aria-labelledby="documents-title">
      <h2 id="documents-title" className="card__title">{t('documents.title')}</h2>
      <p className="muted">{t('documents.intro')}</p>
      {downloadError && <Alert variant="error">{downloadError}</Alert>}

      <DataState state={docs} isEmpty={(list) => list.length === 0} emptyText={t('documents.empty')}>
        {(list) => (
          <div className="table-wrap">
            <table className="table">
              <thead>
                <tr>
                  <th scope="col">{t('documents.type')}</th>
                  <th scope="col">{t('documents.status')}</th>
                  <th scope="col">{t('documents.uploadedOn')}</th>
                  <th scope="col">{t('documents.reason')}</th>
                  <th scope="col"><span className="sr-only">{t('documents.download')}</span></th>
                </tr>
              </thead>
              <tbody>
                {list.map((doc) => (
                  <tr key={doc.id}>
                    <td>{typeLabel(doc.type)}</td>
                    <td><StatusBadge status={doc.status ?? 'pending'} /></td>
                    <td>{doc.uploadedAtUtc ? formatDate(doc.uploadedAtUtc, { dateStyle: 'medium' }) : '—'}</td>
                    <td style={{ whiteSpace: 'normal' }}>{doc.rejectionReason ?? '—'}</td>
                    <td>
                      <div className="filter-row">
                        <Button size="sm" variant="secondary" onClick={() => void handleDownload(doc)}>{t('documents.download')}</Button>
                        {canUpload && doc.status?.toLowerCase() === 'rejected' && (
                          <Button size="sm" variant="accent" onClick={() => startReplace(doc)}>{t('documents.replace')}</Button>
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

      {canUpload && (
        <form onSubmit={handleUpload} noValidate className="stack">
          {replacing && (
            <Alert variant="info">
              {t('documents.replacing', { type: typeLabel(replacing.type) })}{' '}
              <Button size="sm" variant="ghost" onClick={resetForm}>{t('documents.cancelReplace')}</Button>
            </Alert>
          )}
          {error && <Alert variant="error">{error}</Alert>}
          {done && <Alert variant="success">{t('documents.uploaded')}</Alert>}
          <div className="form-grid">
            <SelectField
              id="doc-type"
              label={t('documents.type')}
              value={type}
              onChange={setType}
              placeholder={t('documents.chooseType')}
              options={documentTypes.map((value) => ({ value, label: typeLabel(value) }))}
              required
            />
            {members.length > 0 && (
              <SelectField
                id="doc-member"
                label={t('documents.appliesTo')}
                value={memberId}
                onChange={setMemberId}
                placeholder={t('documents.wholeFamily')}
                options={members.map((m) => ({ value: m.id, label: m.fullName ?? m.id }))}
              />
            )}
            <div className="form-field">
              <label htmlFor="doc-file">{t('documents.file')}</label>
              <input id="doc-file" ref={fileInput} type="file" accept={acceptedUploadTypes} onChange={(event) => setFile(event.target.files?.[0] ?? null)} />
            </div>
          </div>
          <div>
            <Button type="submit" disabled={uploading}>{uploading ? t('documents.uploading') : t('documents.upload')}</Button>
          </div>
        </form>
      )}
    </section>
  )
}
