import { useState, type FormEvent } from 'react'
import { Link, useParams } from 'react-router-dom'
import { Alert } from '../../components/Alert'
import { Button } from '../../components/Button'
import { DataState } from '../../components/DataState'
import { FormField } from '../../components/FormField'
import { Money } from '../../components/Money'
import { PageHeader } from '../../components/PageHeader'
import { StatusBadge } from '../../components/StatusBadge'
import { useTranslation } from '../../i18n/languageContext'
import type { TranslationKey } from '../../i18n/translations/types'
import { emptyNeed, validateNeed, type NeedErrors, type NeedValues } from '../../lib/needForm'
import { useAsync } from '../../lib/useAsync'
import { toApiError } from '../../services/errors'
import { createNeed, listOfficerNeeds } from '../../services/staffService'

/** Field Officer's needs: add a need (description, category, estimated price); status and funding are read-only. */
export function FieldNeedsPage() {
  const { caseId = '' } = useParams()
  const { t } = useTranslation()
  const state = useAsync(() => listOfficerNeeds(caseId), [caseId])
  const [values, setValues] = useState<NeedValues>(emptyNeed())
  const [errors, setErrors] = useState<NeedErrors>({})
  const [formError, setFormError] = useState<string | null>(null)
  const [notice, setNotice] = useState<string | null>(null)
  const [saving, setSaving] = useState(false)

  const set = (name: keyof NeedValues, value: string) => setValues((v) => ({ ...v, [name]: value }))
  const errorFor = (name: keyof NeedValues) => (errors[name] ? t(`staff.needs.errors.${errors[name]}` as TranslationKey) : undefined)

  async function submit(event: FormEvent) {
    event.preventDefault()
    if (saving) return
    const next = validateNeed(values)
    setErrors(next)
    setFormError(null)
    setNotice(null)
    if (Object.keys(next).length) return
    setSaving(true)
    try {
      await createNeed(caseId, values)
      setValues(emptyNeed())
      setNotice(t('staff.needs.added'))
      state.reload()
    } catch (reason) {
      setFormError(toApiError(reason).message || t('common.loadFailed'))
    } finally {
      setSaving(false)
    }
  }

  return (
    <div className="page">
      <PageHeader title={t('staff.needs.title')} intro={t('staff.needs.intro')} actions={<Link to={`/field-officer/cases/${caseId}`}>{t('common.back')}</Link>} />

      <div className="field-needs__layout">
        <section className="card card--stack" aria-labelledby="needs-list-title">
          <h2 id="needs-list-title" className="card__title">{t('staff.needs.listTitle')}</h2>
          <DataState state={state} isEmpty={(list) => list.length === 0} emptyText={t('staff.needs.none')}>
            {(list) => (
              <div className="table-wrap">
                <table className="table">
                  <thead>
                    <tr>
                      <th scope="col">{t('staff.needs.description')}</th>
                      <th scope="col">{t('staff.needs.category')}</th>
                      <th scope="col">{t('staff.needs.price')}</th>
                      <th scope="col">{t('staff.needs.funded')}</th>
                      <th scope="col">{t('cases.detail.status')}</th>
                    </tr>
                  </thead>
                  <tbody>
                    {list.map((need) => (
                      <tr key={need.id}>
                        <td className="field-needs__description">{need.description ?? '—'}</td>
                        <td>{need.category ?? '—'}</td>
                        <td><Money value={need.estimatedPrice} /></td>
                        <td><Money value={need.fundedAmount} /></td>
                        <td><StatusBadge status={need.status} /></td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            )}
          </DataState>
        </section>

        <form onSubmit={submit} noValidate className="card card--stack field-needs__form" aria-labelledby="add-need-title">
          <h2 id="add-need-title" className="card__title">{t('staff.needs.addTitle')}</h2>
          {notice && <Alert variant="success">{notice}</Alert>}
          {formError && <Alert variant="error">{formError}</Alert>}
          <div className="form-grid">
            <FormField id="need-description" label={t('staff.needs.description')} value={values.description} onChange={(v) => set('description', v)} error={errorFor('description')} required />
            <FormField id="need-category" label={t('staff.needs.category')} value={values.category} onChange={(v) => set('category', v)} error={errorFor('category')} required />
            <FormField
              id="need-price"
              label={t('staff.needs.priceInput')}
              value={values.estimatedPrice}
              onChange={(v) => set('estimatedPrice', v)}
              error={errorFor('estimatedPrice')}
              inputMode="decimal"
              required
            />
          </div>
          <div>
            <Button type="submit" disabled={saving}>{saving ? t('staff.needs.adding') : t('staff.needs.add')}</Button>
          </div>
        </form>
      </div>
    </div>
  )
}
