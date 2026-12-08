import { useCallback, useEffect, useState } from 'react'
import type { FormEvent } from 'react'
import { Alert } from '../../components/Alert'
import { Button } from '../../components/Button'
import { FormField } from '../../components/FormField'
import { LoadingIndicator } from '../../components/LoadingIndicator'
import { SelectField } from '../../components/SelectField'
import { getApiErrorMessage } from '../../services/errors'
import { createNeed, listNeeds, listNeedsForReview, recordPartialAssistance } from '../../services/needService'
import type { ReviewerNeed, SpecificNeed } from '../../types/needs'

// The reviewer view has no price, funded amount or funding status (FR-ROLE-8).
type NeedView = SpecificNeed | ReviewerNeed

const statusLabels: Record<string, string> = {
  Open: 'مفتوح',
  Funded: 'تم التمويل',
  Purchased: 'تم الشراء',
  Closed: 'مغلق',
}

interface NeedsSectionProps {
  caseId: string
  mode: 'officer' | 'reviewer'
  caseStatus: string
}

function PartialAssistanceForm({
  need,
  canEdit,
  onSaved,
}: {
  need: ReviewerNeed
  canEdit: boolean
  onSaved: () => Promise<void>
}) {
  const [suitable, setSuitable] = useState(
    need.partialAssistanceSuitable === null || need.partialAssistanceSuitable === undefined
      ? ''
      : String(need.partialAssistanceSuitable),
  )
  const [reason, setReason] = useState(need.partialAssistanceReason ?? '')
  const [error, setError] = useState('')
  const [isSaving, setIsSaving] = useState(false)

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    setError('')
    if (suitable === '') {
      setError('اختر القرار.')
      return
    }
    if (!reason.trim()) {
      setError('السبب مطلوب.')
      return
    }
    setIsSaving(true)
    try {
      await recordPartialAssistance(need.id, { suitable: suitable === 'true', reason: reason.trim() })
      await onSaved()
    } catch (reasonError: unknown) {
      setError(getApiErrorMessage(reasonError, 'تعذر حفظ القرار.'))
    } finally {
      setIsSaving(false)
    }
  }

  if (!canEdit) {
    return (
      <p className="muted">
        {need.partialAssistanceSuitable === null || need.partialAssistanceSuitable === undefined
          ? 'لم يُسجَّل قرار المساعدة الجزئية بعد.'
          : `${need.partialAssistanceSuitable ? 'مناسب' : 'غير مناسب'} للمساعدة الجزئية: ${need.partialAssistanceReason ?? ''}`}
      </p>
    )
  }

  return (
    <form className="stack" onSubmit={handleSubmit} noValidate>
      <SelectField
        id={`partial-${need.id}`}
        label="هل المساعدة الجزئية مناسبة؟"
        value={suitable}
        onChange={setSuitable}
        placeholder="اختر القرار"
        options={[
          { value: 'true', label: 'مناسبة' },
          { value: 'false', label: 'غير مناسبة (يلزم تمويل كامل)' },
        ]}
        required
      />
      <div className="form-field">
        <label htmlFor={`partial-reason-${need.id}`}>السبب</label>
        <textarea
          id={`partial-reason-${need.id}`}
          value={reason}
          maxLength={1000}
          onChange={(event) => setReason(event.target.value)}
        />
      </div>
      {error && <Alert variant="error">{error}</Alert>}
      <Button type="submit" size="sm" disabled={isSaving}>
        {isSaving ? 'جارٍ الحفظ…' : 'حفظ القرار'}
      </Button>
    </form>
  )
}

export function NeedsSection({ caseId, mode, caseStatus }: NeedsSectionProps) {
  const [needs, setNeeds] = useState<NeedView[]>([])
  const [isLoading, setIsLoading] = useState(true)
  const [loadError, setLoadError] = useState('')
  const [description, setDescription] = useState('')
  const [category, setCategory] = useState('')
  const [price, setPrice] = useState('')
  const [formError, setFormError] = useState('')
  const [successMessage, setSuccessMessage] = useState('')
  const [isSaving, setIsSaving] = useState(false)

  const isPendingReview = caseStatus === 'PendingReview'

  const load = useCallback(async () => {
    try {
      setNeeds(mode === 'reviewer' ? await listNeedsForReview(caseId) : await listNeeds(caseId))
      setLoadError('')
    } catch (reason: unknown) {
      setLoadError(getApiErrorMessage(reason, 'تعذر تحميل الاحتياجات.'))
    } finally {
      setIsLoading(false)
    }
  }, [caseId, mode])

  useEffect(() => {
    void load()
  }, [load])

  async function handleCreate(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    setFormError('')
    setSuccessMessage('')

    const value = Number(price)
    if (!description.trim() || !category.trim()) {
      setFormError('الوصف والتصنيف مطلوبان.')
      return
    }
    if (price.trim() === '' || Number.isNaN(value) || value <= 0) {
      setFormError('السعر التقديري يجب أن يكون أكبر من صفر.')
      return
    }

    setIsSaving(true)
    try {
      await createNeed(caseId, { description: description.trim(), category: category.trim(), estimatedPrice: value })
      setDescription('')
      setCategory('')
      setPrice('')
      setSuccessMessage('تمت إضافة الاحتياج.')
      await load()
    } catch (reason: unknown) {
      setFormError(getApiErrorMessage(reason, 'تعذر حفظ الاحتياج.'))
    } finally {
      setIsSaving(false)
    }
  }

  return (
    <section className="card card--stack" aria-labelledby="needs-heading">
      <h2 id="needs-heading">الاحتياجات الخاصة</h2>

      {mode === 'officer' && isPendingReview && (
        <form className="stack" onSubmit={handleCreate} noValidate>
          <FormField id="needDescription" label="وصف الاحتياج" value={description}
            onChange={setDescription} maxLength={1000} required />
          <FormField id="needCategory" label="التصنيف" value={category}
            onChange={setCategory} maxLength={100} required />
          <FormField id="needPrice" label="السعر التقديري" value={price}
            onChange={setPrice} type="number" inputMode="decimal" min={0} step={0.01} required />
          {formError && <Alert variant="error">{formError}</Alert>}
          {successMessage && <Alert variant="success">{successMessage}</Alert>}
          <Button type="submit" disabled={isSaving}>
            {isSaving ? 'جارٍ الحفظ…' : 'إضافة احتياج'}
          </Button>
        </form>
      )}
      {mode === 'officer' && !isPendingReview && (
        <Alert variant="info">تُضاف الاحتياجات فقط أثناء حالة قيد المراجعة.</Alert>
      )}

      {isLoading ? (
        <LoadingIndicator label="جارٍ تحميل الاحتياجات…" />
      ) : loadError ? (
        <Alert variant="error">{loadError}</Alert>
      ) : needs.length === 0 ? (
        <Alert variant="info">لا توجد احتياجات خاصة مسجلة.</Alert>
      ) : (
        <ul className="item-list">
          {needs.map((need) => (
            <li className="item-list__item" key={need.id}>
              <div className="item-list__meta">
                <strong>{need.description}</strong>
                {'status' in need && (
                  <span className="chip">{statusLabels[need.status] ?? need.status}</span>
                )}
              </div>
              <div className="item-list__meta">
                <span>التصنيف: {need.category}</span>
                {'estimatedPrice' in need && (
                  <>
                    <span>السعر التقديري: {need.estimatedPrice.toLocaleString('ar-EG')}</span>
                    <span>الممول: {need.fundedAmount.toLocaleString('ar-EG')}</span>
                  </>
                )}
              </div>
              {mode === 'reviewer' && (
                <PartialAssistanceForm need={need} canEdit={isPendingReview} onSaved={load} />
              )}
            </li>
          ))}
        </ul>
      )}
    </section>
  )
}