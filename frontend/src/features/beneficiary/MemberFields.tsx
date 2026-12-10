import { FormField } from '../../components/FormField'
import { SelectField } from '../../components/SelectField'
import { useTranslation } from '../../i18n/languageContext'
import type { TranslationKey } from '../../i18n/translations/types'
import { genderOptions, relationshipOptions, type FieldError, type MemberField, type MemberValues } from '../../lib/familyForm'

interface Props {
  idPrefix: string
  values: MemberValues
  errors: Partial<Record<MemberField, FieldError | string>>
  onChange: (field: MemberField, value: string | boolean) => void
  allowHouseholdHead?: boolean
}

const fieldErrors: readonly FieldError[] = ['required', 'future', 'adultIdRequired']
const isFieldError = (error: string): error is FieldError => fieldErrors.some((known) => known === error)

/** Member fields shared by onboarding and the "add a member" form. */
export function MemberFields({ idPrefix, values, errors, onChange, allowHouseholdHead = false }: Props) {
  const { t } = useTranslation()
  const err = (field: MemberField) => {
    const error = errors[field]
    if (!error) return undefined
    return isFieldError(error) ? t(`family.errors.${error}` as TranslationKey) : error
  }
  return (
    <div className="family-member-fields">
      <div className="form-grid">
        <FormField
          id={`${idPrefix}-fullName`}
          label={t('family.fields.fullName')}
          value={values.fullName}
          onChange={(v) => onChange('fullName', v)}
          error={err('fullName')}
          required
        />
        <FormField
          id={`${idPrefix}-nationalId`}
          label={t('family.fields.nationalId')}
          value={values.nationalId}
          onChange={(v) => onChange('nationalId', v)}
          error={err('nationalId')}
          hint={t('family.fields.nationalIdHint')}
          inputMode="numeric"
        />
        <SelectField
          id={`${idPrefix}-gender`}
          label={t('family.fields.gender')}
          value={values.gender}
          onChange={(v) => onChange('gender', v)}
          error={err('gender')}
          placeholder={t('survey.choose')}
          options={genderOptions.map((value) => ({ value, label: t(`family.genders.${value}` as TranslationKey) }))}
          required
        />
        {values.isHouseholdHead ? (
          <p className="muted">{t('family.onboarding.selectedHead')}</p>
        ) : (
          <SelectField
            id={`${idPrefix}-relationship`}
            label={t('family.fields.relationship')}
            value={values.relationship}
            onChange={(v) => onChange('relationship', v)}
            error={err('relationship')}
            placeholder={t('survey.choose')}
            options={relationshipOptions.map((value) => ({ value, label: t(`family.relationships.${value}` as TranslationKey) }))}
            required
          />
        )}
        <FormField
          id={`${idPrefix}-dateOfBirth`}
          type="date"
          label={t('family.fields.dateOfBirth')}
          value={values.dateOfBirth}
          onChange={(v) => onChange('dateOfBirth', v)}
          error={err('dateOfBirth')}
          required
        />
      </div>
      <div className="family-member-fields__flags">
        <label className={`choice${values.isProvider ? ' choice--selected' : ''}`} htmlFor={`${idPrefix}-provider`}>
          <input
            id={`${idPrefix}-provider`}
            type="checkbox"
            checked={values.isProvider}
            onChange={(event) => onChange('isProvider', event.target.checked)}
          />
          <span>{t('family.fields.isProvider')}</span>
        </label>
        {allowHouseholdHead && (
          <label className={`choice${values.isHouseholdHead ? ' choice--selected' : ''}`} htmlFor={`${idPrefix}-householdHead`}>
            <input
              id={`${idPrefix}-householdHead`}
              type="radio"
              name="onboarding-household-head"
              checked={values.isHouseholdHead}
              onChange={() => onChange('isHouseholdHead', true)}
            />
            <span>{t('family.onboarding.markHouseholdHead')}</span>
          </label>
        )}
      </div>
    </div>
  )
}
