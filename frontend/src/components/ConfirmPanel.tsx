import { useState } from 'react'
import { useTranslation } from '../i18n/languageContext'
import { Button } from './Button'

interface Props {
  title: string
  message: string
  confirmLabel: string
  /** When set, the person must write a comment before confirming. */
  commentLabel?: string
  /** With a comment field, allows confirming without writing anything. */
  commentOptional?: boolean
  busy?: boolean
  onConfirm: (comment: string) => void
  onCancel: () => void
}

/** Inline confirmation for consequential actions; the confirm button locks while busy. */
export function ConfirmPanel({ title, message, confirmLabel, commentLabel, commentOptional = false, busy = false, onConfirm, onCancel }: Props) {
  const { t } = useTranslation()
  const [comment, setComment] = useState('')
  const [showError, setShowError] = useState(false)

  function confirm() {
    if (busy) return
    if (commentLabel && !commentOptional && !comment.trim()) {
      setShowError(true)
      return
    }
    onConfirm(comment.trim())
  }

  return (
    <section className="confirm-panel" role="alertdialog" aria-labelledby="confirm-title" aria-describedby="confirm-message">
      <h3 id="confirm-title" className="card__title">{title}</h3>
      <p id="confirm-message">{message}</p>
      {commentLabel && (
        <div className="form-field">
          <label htmlFor="confirm-comment">{commentLabel}</label>
          <textarea
            id="confirm-comment"
            rows={3}
            value={comment}
            aria-invalid={showError}
            onChange={(event) => setComment(event.target.value)}
          />
          {showError && <span className="field-error">{t('common.commentRequired')}</span>}
        </div>
      )}
      <div className="filter-row">
        <Button variant="accent" onClick={confirm} disabled={busy}>{confirmLabel}</Button>
        <Button variant="secondary" onClick={onCancel} disabled={busy}>{t('common.cancel')}</Button>
      </div>
    </section>
  )
}
