import { useState, type FormEvent } from 'react'
import { Alert } from '../../components/Alert'
import { Button } from '../../components/Button'
import { DataState } from '../../components/DataState'
import { SelectField } from '../../components/SelectField'
import { useTranslation } from '../../i18n/languageContext'
import { validatePartial, type PartialProblem } from '../../lib/needForm'
import { useAsync } from '../../lib/useAsync'
import { toApiError } from '../../services/errors'
import { listReviewerNeeds, recordPartialAssistance } from '../../services/staffService'
import type { ReviewerNeed } from '../../types/staff'

function PartialForm({ need, onSaved }: { need: ReviewerNeed; onSaved: () => void }) {
  const { t } = useTranslation()
  const [choice, setChoice] = useState(need.partialSuitable === null ? '' : need.partialSuitable ? 'yes' : 'no')
  const [reason, setReason] = useState(need.partialReason ?? '')
  const [problem, setProblem] = useState<PartialProblem | null>(null)
  const [error, setError] = useState<string | null>(null)
  const [saving, setSaving] = useState(false)

  async function submit(event: FormEvent) {
    event.preventDefault()
    if (saving) return
    const found = validatePartial(choice, reason)
    setProblem(found)
    setError(null)
    if (found) return
    setSaving(true)
    try {
      await recordPartialAssistance(need.id, choice === 'yes', reason.trim())
      onSaved()
    } catch (reason2) {
      setError(toApiError(reason2).message || t('common.loadFailed'))
    } finally {
      setSaving(false)
    }
  }

  return (
    <form onSubmit={submit} noValidate className="stack">
      {error && <Alert variant="error">{error}</Alert>}
      <div className="form-grid">
        <SelectField
          id={`partial-${need.id}`}
          label={t('staff.needs.partialQuestion')}
          value={choice}
          onChange={setChoice}
          placeholder={t('survey.choose')}
          options={[
            { value: 'yes', label: t('staff.needs.suitable') },
            { value: 'no', label: t('staff.needs.notSuitable') },
          ]}
          error={problem === 'choiceRequired' ? t('staff.needs.errors.choiceRequired') : undefined}
          required
        />
        <div className="form-field">
          <label htmlFor={`partial-reason-${need.id}`}>{t('staff.needs.partialReason')}</label>
          <textarea
            id={`partial-reason-${need.id}`}
            rows={3}
            value={reason}
            aria-invalid={problem === 'reasonRequired'}
            onChange={(event) => setReason(event.target.value)}
          />
          {problem === 'reasonRequired' && <span className="field-error">{t('staff.needs.errors.reasonRequired')}</span>}
        </div>
      </div>
      <div>
        <Button type="submit" size="sm" disabled={saving}>{saving ? t('staff.needs.saving') : t('staff.needs.save')}</Button>
      </div>
    </form>
  )
}

/** Reviewer-safe needs: description, category and the partial-assistance decision only. No prices or funding. */
export function ReviewerNeedsPanel({ caseId, canRecord }: { caseId: string; canRecord: boolean }) {
  const { t } = useTranslation()
  const state = useAsync(() => listReviewerNeeds(caseId), [caseId])
  const [notice, setNotice] = useState<string | null>(null)

  return (
    <section className="card card--stack" aria-labelledby="reviewer-needs-title">
      <h2 id="reviewer-needs-title" className="card__title">{t('staff.needs.reviewTitle')}</h2>
      <p className="muted">{t('staff.needs.reviewIntro')}</p>
      {notice && <Alert variant="success">{notice}</Alert>}
      <DataState state={state} isEmpty={(list) => list.length === 0} emptyText={t('staff.needs.none')}>
        {(list) => (
          <ul className="plain-list stack">
            {list.map((need) => (
              <li key={need.id} className="card card--stack">
                <strong>{need.description ?? '—'}</strong>
                {need.category && <span className="muted">{t('staff.needs.category')}: {need.category}</span>}
                {need.partialSuitable !== null && (
                  <span>
                    {need.partialSuitable ? t('staff.needs.suitable') : t('staff.needs.notSuitable')}
                    {need.partialReason ? ` — ${need.partialReason}` : ''}
                  </span>
                )}
                {canRecord && (
                  <PartialForm
                    key={`${need.id}-${need.partialSuitable}`}
                    need={need}
                    onSaved={() => {
                      setNotice(t('staff.needs.saved'))
                      state.reload()
                    }}
                  />
                )}
              </li>
            ))}
          </ul>
        )}
      </DataState>
    </section>
  )
}
