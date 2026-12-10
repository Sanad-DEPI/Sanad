import { useState, type FormEvent } from 'react'
import { Alert } from '../../components/Alert'
import { Button } from '../../components/Button'
import { FormField } from '../../components/FormField'
import { SelectField } from '../../components/SelectField'
import { useTranslation } from '../../i18n/languageContext'
import type { TranslationKey } from '../../i18n/translations/types'
import { surveyFields, surveyLabelKey, surveyOptionKey, validateSurvey, type SurveyErrors, type SurveyFieldName, type SurveyValues } from '../../lib/survey'
import { toApiError } from '../../services/errors'

interface Props {
  initial: SurveyValues
  submitLabel: string
  busyLabel: string
  onSubmit: (values: SurveyValues) => Promise<void>
}

/** Full case survey (12 fields from the brief). Validates locally, then shows backend messages as returned. */
export function SurveyForm({ initial, submitLabel, busyLabel, onSubmit }: Props) {
  const { t } = useTranslation()
  const [values, setValues] = useState<SurveyValues>(initial)
  const [errors, setErrors] = useState<SurveyErrors>({})
  const [serverErrors, setServerErrors] = useState<Partial<Record<SurveyFieldName, string>>>({})
  const [formError, setFormError] = useState<string | null>(null)
  const [saving, setSaving] = useState(false)

  const set = (name: SurveyFieldName, value: string) => setValues((v) => ({ ...v, [name]: value }))
  const errorFor = (name: SurveyFieldName) =>
    errors[name] ? t(`survey.errors.${errors[name]}` as TranslationKey) : serverErrors[name]

  async function handleSubmit(event: FormEvent) {
    event.preventDefault()
    if (saving) return
    const next = validateSurvey(values)
    setErrors(next)
    setServerErrors({})
    setFormError(null)
    if (Object.keys(next).length) return
    setSaving(true)
    try {
      await onSubmit(values)
    } catch (error) {
      const apiError = toApiError(error)
      const fields: Partial<Record<SurveyFieldName, string>> = {}
      for (const field of surveyFields) if (apiError.fieldErrors[field.name]?.length) fields[field.name] = apiError.fieldErrors[field.name][0]
      setServerErrors(fields)
      setFormError(apiError.message || t('common.loadFailed'))
    } finally {
      setSaving(false)
    }
  }

  return (
    <form onSubmit={handleSubmit} noValidate className="card card--stack">
      {formError && <Alert variant="error">{formError}</Alert>}
      <div className="form-grid">
        {surveyFields.map((field) =>
          field.kind === 'choice' ? (
            <SelectField
              key={field.name}
              id={`survey-${field.name}`}
              label={t(surveyLabelKey(field.name))}
              value={values[field.name]}
              onChange={(v) => set(field.name, v)}
              error={errorFor(field.name)}
              hint={
                field.name === 'housingType' && values.housingType === 'Rented'
                  ? t('survey.rentedHousingProofHint')
                  : field.name === 'providerStatus' && values.providerStatus === 'Employed'
                    ? t('survey.incomeProofRequiredHint')
                    : field.name === 'providerStatus' && values.providerStatus === 'Irregular'
                      ? t('survey.incomeProofOptionalHint')
                      : undefined
              }
              placeholder={t('survey.choose')}
              options={(field.options ?? []).map((value) => ({ value, label: t(surveyOptionKey(field.name, value)) }))}
              required
            />
          ) : (
            <FormField
              key={field.name}
              id={`survey-${field.name}`}
              label={t(surveyLabelKey(field.name))}
              value={values[field.name]}
              onChange={(v) => set(field.name, v)}
              error={errorFor(field.name)}
              hint={field.name === 'monthlyMedicalSpend' ? t('survey.medicalProofHint') : undefined}
              inputMode={field.kind === 'money' ? 'decimal' : 'numeric'}
              required
            />
          ),
        )}
      </div>
      <div>
        <Button type="submit" disabled={saving}>{saving ? busyLabel : submitLabel}</Button>
      </div>
    </form>
  )
}
