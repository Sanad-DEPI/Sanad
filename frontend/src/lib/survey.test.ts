import { describe, expect, it } from 'vitest'
import { emptySurvey, surveyRequestBody, surveyToBody, validateSurvey, type SurveyValues } from './survey'

const valid = (): SurveyValues => ({
  monthlyIncome: '2500',
  monthlyRent: '800.50',
  familySize: '5',
  housingType: 'Rented',
  providerStatus: 'Irregular',
  childrenUnder6: '1',
  chronicIllnessCount: '0',
  disabilitySeverity: 'None',
  monthlyMedicalSpend: '300',
  schoolAgeChildren: '3',
  childrenInSchool: '2',
  homeCondition: 'Fair',
})

describe('validateSurvey', () => {
  it('accepts a complete survey', () => {
    expect(validateSurvey(valid())).toEqual({})
  })

  it('requires every field', () => {
    const errors = validateSurvey(emptySurvey())
    expect(Object.keys(errors)).toHaveLength(12)
    expect(errors.monthlyIncome).toBe('required')
  })

  it('rejects non-numbers, negatives and fractional counts', () => {
    const errors = validateSurvey({ ...valid(), monthlyIncome: 'abc', familySize: '2.5', childrenUnder6: '-1' })
    expect(errors.monthlyIncome).toBe('invalid')
    expect(errors.familySize).toBe('invalid')
    expect(errors.childrenUnder6).toBe('invalid')
  })

  it('needs at least one person in the household', () => {
    expect(validateSurvey({ ...valid(), familySize: '0' }).familySize).toBe('min')
  })

  it('does not allow more children in school than school-age children', () => {
    expect(validateSurvey({ ...valid(), schoolAgeChildren: '1', childrenInSchool: '2' }).childrenInSchool).toBe('exceeds')
  })

  it('does not allow more under-6 children than household members', () => {
    expect(validateSurvey({ ...valid(), familySize: '2', childrenUnder6: '3' }).childrenUnder6).toBe('exceeds')
  })

  it('accepts Arabic-Indic digits', () => {
    expect(validateSurvey({ ...valid(), monthlyIncome: '٢٥٠٠' })).toEqual({})
    expect(surveyToBody({ ...valid(), monthlyIncome: '٢٥٠٠' }).monthlyIncome).toBe(2500)
  })
})

describe('surveyToBody', () => {
  it('sends numbers as numbers and choices as their option value', () => {
    const body = surveyToBody(valid())
    expect(body.monthlyRent).toBe(800.5)
    expect(body.familySize).toBe(5)
    expect(body.housingType).toBe('Rented')
    expect(body).toMatchObject({
      needsIncomeProof: false,
      needsMedicalProof: true,
      needsHousingProof: true,
    })
    expect(Object.keys(body)).toHaveLength(15)
  })

  it('derives proof requirements from the approved survey answers', () => {
    const body = surveyToBody({
      ...valid(),
      providerStatus: 'Employed',
      monthlyMedicalSpend: '0',
      housingType: 'Owned',
    })
    expect(body).toMatchObject({
      needsIncomeProof: true,
      needsMedicalProof: false,
      needsHousingProof: false,
    })
  })

  it('wraps the survey using the API request contract', () => {
    const survey = surveyToBody(valid())
    expect(surveyRequestBody(valid())).toEqual({ survey })
  })
})
