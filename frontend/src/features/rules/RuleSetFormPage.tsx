import { useState, type FormEvent } from 'react'
import { Link, useNavigate, useParams } from 'react-router-dom'
import { Alert } from '../../components/Alert'
import { Button } from '../../components/Button'
import { DataState } from '../../components/DataState'
import { FormField } from '../../components/FormField'
import { PageHeader } from '../../components/PageHeader'
import { useTranslation } from '../../i18n/languageContext'
import type { TranslationKey } from '../../i18n/translations/types'
import {
  acceptedWeightTotals, emptyRule, numberNames, ruleToValues, validateRule, weightNames, weightTotal,
  type RuleErrors, type RuleValues,
} from '../../lib/ruleSet'
import { useAsync } from '../../lib/useAsync'
import { toApiError } from '../../services/errors'
import { createRuleSet, findRuleSet, updateRuleSet } from '../../services/rulesService'
import type { RuleSet } from '../../types/rules'

function RuleForm({ initial, existing }: { initial: RuleValues; existing: RuleSet | null }) {
  const { t, formatNumber } = useTranslation()
  const navigate = useNavigate()
  const [values, setValues] = useState<RuleValues>(initial)
  const [errors, setErrors] = useState<RuleErrors>({})
  const [formError, setFormError] = useState<string | null>(null)
  const [saving, setSaving] = useState(false)
  const set = (name: keyof RuleValues, value: string) => setValues((v) => ({ ...v, [name]: value }))
  const total = weightTotal(values)
  const errorFor = (name: keyof RuleErrors) =>
    errors[name] ? t(`rules.form.errors.${errors[name]}` as TranslationKey, { totals: acceptedWeightTotals.map((n) => formatNumber(n)).join(' / ') }) : undefined

  async function submit(event: FormEvent) {
    event.preventDefault()
    if (saving) return
    const next = validateRule(values)
    setErrors(next)
    setFormError(null)
    if (Object.keys(next).length) return
    setSaving(true)
    try {
      const saved = existing ? await updateRuleSet(existing.id, values) : await createRuleSet(values)
      const id = saved.id || existing?.id
      navigate(id ? `/scoring-rules/${id}` : '/scoring-rules')
    } catch (reason) {
      setFormError(toApiError(reason).message || t('common.loadFailed'))
      setSaving(false)
    }
  }

  return (
    <form onSubmit={submit} noValidate className="card card--stack" aria-labelledby="rule-form-title">
      <h2 id="rule-form-title" className="card__title">{t('rules.form.weights')}</h2>
      <p className="muted">{t('rules.form.weightsHint', { totals: acceptedWeightTotals.map((n) => formatNumber(n)).join(' / ') })}</p>
      {formError && <Alert variant="error">{formError}</Alert>}
      <div className="form-grid">
        {weightNames.map((name) => (
          <FormField key={name} id={name} label={t(`rules.params.${name}` as TranslationKey)} value={values[name]} onChange={(v) => set(name, v)} error={errorFor(name)} inputMode="decimal" required />
        ))}
      </div>
      <p role="status" className={errors.weightTotal ? 'field-error' : 'muted'}>
        {total === null ? t('rules.form.totalUnknown') : t('rules.form.total', { total: formatNumber(total, { maximumFractionDigits: 6 }) })}
        {errors.weightTotal && ` ${errorFor('weightTotal')}`}
      </p>

      <h2 className="card__title">{t('rules.form.parameters')}</h2>
      <div className="form-grid">
        {numberNames.map((name) => (
          <FormField key={name} id={name} label={t(`rules.params.${name}` as TranslationKey)} value={values[name]} onChange={(v) => set(name, v)} error={errorFor(name)} inputMode="decimal" required />
        ))}
      </div>

      <div className="form-field">
        <label htmlFor="pointTablesJson">{t('rules.params.pointTables')}</label>
        <textarea
          id="pointTablesJson"
          name="pointTablesJson"
          rows={10}
          dir="ltr"
          className="monospace"
          value={values.pointTablesJson}
          aria-invalid={Boolean(errors.pointTablesJson)}
          aria-describedby="pointTablesJson-hint"
          onChange={(event) => set('pointTablesJson', event.target.value)}
        />
        <span className={errors.pointTablesJson ? 'field-error' : 'muted'} id="pointTablesJson-hint">
          {errors.pointTablesJson ? errorFor('pointTablesJson') : t('rules.form.pointTablesHint')}
        </span>
      </div>

      <div className="filter-row">
        <Button type="submit" disabled={saving}>{saving ? t('rules.form.saving') : t('rules.form.save')}</Button>
        <Link to={existing ? `/scoring-rules/${existing.id}` : '/scoring-rules'}>{t('common.cancel')}</Link>
      </div>
    </form>
  )
}

/** Manager only: create a draft (`/scoring-rules/new`) or edit one (`/scoring-rules/:id/edit`). Only drafts can be edited. */
export function RuleSetFormPage() {
  const { ruleSetId } = useParams()
  const { t } = useTranslation()
  const editing = Boolean(ruleSetId)
  const state = useAsync(() => (ruleSetId ? findRuleSet(ruleSetId) : Promise.resolve({ ruleSet: null })), [ruleSetId])

  return (
    <div className="page">
      <PageHeader
        title={editing ? t('rules.form.editTitle') : t('rules.form.newTitle')}
        intro={t('rules.form.intro')}
        actions={<Link to="/scoring-rules">{t('rules.detail.back')}</Link>}
      />
      {!editing && <RuleForm initial={emptyRule()} existing={null} />}
      {editing && (
        <DataState state={state}>
          {({ ruleSet: existing }) => {
            if (existing === null) return <p className="muted state-block">{t('rules.detail.notFound')}</p>
            if ((existing.status ?? '').toLowerCase() !== 'draft') return <Alert variant="info">{t('rules.form.notDraft')}</Alert>
            return <RuleForm initial={ruleToValues(existing)} existing={existing} />
          }}
        </DataState>
      )}
    </div>
  )
}
