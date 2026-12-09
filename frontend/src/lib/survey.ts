import type { TranslationKey } from '../i18n/translations/types'

// The backend request/response DTOs were not part of the upload. Everything the UI assumes
// about the case survey lives in this file: field names (from the product brief) and the
// option values for the four choice fields (UNVERIFIED, confirm against the backend enums).
export type SurveyKind = 'money' | 'count' | 'choice'

export interface SurveyField {
  name: SurveyFieldName
  kind: SurveyKind
  /** Minimum allowed value for numeric fields. */
  min?: number
  options?: readonly string[]
}

export const surveyFieldNames = [
  'monthlyIncome',
  'monthlyRent',
  'familySize',
  'housingType',
  'providerStatus',
  'childrenUnder6',
  'chronicIllnessCount',
  'disabilitySeverity',
  'monthlyMedicalSpend',
  'schoolAgeChildren',
  'childrenInSchool',
  'homeCondition',
] as const

export type SurveyFieldName = (typeof surveyFieldNames)[number]
export type SurveyValues = Record<SurveyFieldName, string>

export const surveyFields: readonly SurveyField[] = [
  { name: 'familySize', kind: 'count', min: 1 },
  { name: 'monthlyIncome', kind: 'money', min: 0 },
  { name: 'monthlyRent', kind: 'money', min: 0 },
  { name: 'housingType', kind: 'choice', options: ['Owned', 'Rented', 'Shared', 'Informal'] },
  { name: 'homeCondition', kind: 'choice', options: ['Good', 'Fair', 'Poor', 'Unsafe'] },
  { name: 'providerStatus', kind: 'choice', options: ['Employed', 'Irregular', 'Unemployed', 'Disabled', 'Absent'] },
  { name: 'childrenUnder6', kind: 'count', min: 0 },
  { name: 'schoolAgeChildren', kind: 'count', min: 0 },
  { name: 'childrenInSchool', kind: 'count', min: 0 },
  { name: 'chronicIllnessCount', kind: 'count', min: 0 },
  { name: 'disabilitySeverity', kind: 'choice', options: ['None', 'Mild', 'Moderate', 'Severe'] },
  { name: 'monthlyMedicalSpend', kind: 'money', min: 0 },
]

export const emptySurvey = (): SurveyValues =>
  Object.fromEntries(surveyFieldNames.map((name) => [name, ''])) as SurveyValues

export const surveyLabelKey = (name: SurveyFieldName) => `survey.fields.${name}` as TranslationKey
export const surveyOptionKey = (name: SurveyFieldName, value: string) => `survey.options.${name}.${value}` as TranslationKey

export type SurveyErrorCode = 'required' | 'invalid' | 'min' | 'exceeds'
export type SurveyErrors = Partial<Record<SurveyFieldName, SurveyErrorCode>>

function parseNumber(raw: string, integer: boolean): number | null {
  const text = raw.trim().replace(/[٠-٩]/g, (d) => String('٠١٢٣٤٥٦٧٨٩'.indexOf(d))).replace(/٫/g, '.')
  if (!text || !/^\d+(\.\d+)?$/.test(text)) return null
  const value = Number(text)
  if (!Number.isFinite(value)) return null
  return integer && !Number.isInteger(value) ? null : value
}

/** Validates the form values; returns per-field error codes (empty object = valid). */
export function validateSurvey(values: SurveyValues): SurveyErrors {
  const errors: SurveyErrors = {}
  for (const field of surveyFields) {
    const raw = values[field.name].trim()
    if (!raw) {
      errors[field.name] = 'required'
      continue
    }
    if (field.kind === 'choice') continue
    const value = parseNumber(raw, field.kind === 'count')
    if (value === null) errors[field.name] = 'invalid'
    else if (value < (field.min ?? 0)) errors[field.name] = 'min'
  }
  const school = parseNumber(values.schoolAgeChildren, true)
  const inSchool = parseNumber(values.childrenInSchool, true)
  if (!errors.childrenInSchool && school !== null && inSchool !== null && inSchool > school) errors.childrenInSchool = 'exceeds'
  const size = parseNumber(values.familySize, true)
  const under6 = parseNumber(values.childrenUnder6, true)
  if (!errors.childrenUnder6 && size !== null && under6 !== null && under6 > size) errors.childrenUnder6 = 'exceeds'
  return errors
}

/** Builds the request body (numbers as numbers, choices as the selected option value). */
export function surveyToBody(values: SurveyValues): Record<SurveyFieldName, number | string> {
  const body = {} as Record<SurveyFieldName, number | string>
  for (const field of surveyFields) {
    body[field.name] = field.kind === 'choice' ? values[field.name].trim() : (parseNumber(values[field.name], field.kind === 'count') ?? 0)
  }
  return body
}
