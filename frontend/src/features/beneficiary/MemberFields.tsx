import { FormField } from '../../components/FormField'
import { SelectField } from '../../components/SelectField'
import { useTranslation } from '../../i18n/languageContext'
import type { TranslationKey } from '../../i18n/translations/types'
import { relationshipOptions, type FieldError, type MemberField, type MemberValues } from '../../lib/familyForm'

interface Props {
  idPrefix: string
  values: MemberValues
  errors: Partial<Record<MemberField, FieldError>>
  onChange: (field: MemberField, value: string) => void
}

/** The three member inputs, shared by family onboarding and the "add a member" form. */
export function MemberFields({ idPrefix, values, errors, onChange }: Props) {
  const { t } = useTranslation()
  const err = (field: MemberField) => (errors[field] ? t(`family.errors.${errors[field]}` as TranslationKey) : undefined)
  return (
    <div className="form-grid">
      <FormField id={`${idPrefix}-fullName`} label={t('family.fields.fullName')} value={values.fullName} onChange={(v) => onChange('fullName', v)} error={err('fullName')} required />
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
      <FormField id={`${idPrefix}-dateOfBirth`} type="date" label={t('family.fields.dateOfBirth')} value={values.dateOfBirth} onChange={(v) => onChange('dateOfBirth', v)} error={err('dateOfBirth')} required />
    </div>
  )
}
