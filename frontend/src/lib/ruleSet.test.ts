import { describe, expect, it } from 'vitest'
import type { RuleSet } from '../types/rules'
import { emptyRule, parseDecimal, ruleActions, ruleToBody, ruleToValues, validateRule, weightTotal, type RuleValues } from './ruleSet'

const valid: RuleValues = {
  financialWeight: '40', socialWeight: '30', healthWeight: '20', educationWeight: '10',
  povertyThreshold: '3500', waitLambda: '0.05', waitMaxDays: '180', pointTablesJson: '{"housing":{"Owned":0}}',
}

const base: RuleSet = {
  id: 'r1', name: null, version: 1, status: 'Draft', reviewOutcome: null, reviewComment: null,
  financialWeight: 40, socialWeight: 30, healthWeight: 20, educationWeight: 10,
  povertyThreshold: 3500, waitLambda: 0.05, waitMaxDays: 180, pointTablesJson: '{}', extras: [],
}

describe('rule set form', () => {
  it('accepts a complete set whose weights add up to 100', () => {
    expect(validateRule(valid)).toEqual({})
  })

  it('accepts weights that add up to 1 (fractions are summed exactly enough)', () => {
    const fractions = { ...valid, financialWeight: '0.4', socialWeight: '0.3', healthWeight: '0.2', educationWeight: '0.1' }
    expect(weightTotal(fractions)).toBe(1)
    expect(validateRule(fractions)).toEqual({})
  })

  it('refuses weights that do not add up and says so on the total', () => {
    expect(validateRule({ ...valid, educationWeight: '15' }).weightTotal).toBe('weightTotal')
  })

  it('requires every field and reports unusable numbers', () => {
    const errors = validateRule(emptyRule())
    expect(errors.financialWeight).toBe('required')
    expect(errors.waitMaxDays).toBe('required')
    expect(errors.pointTablesJson).toBe('required')
    expect(validateRule({ ...valid, povertyThreshold: '-5' }).povertyThreshold).toBe('invalidNumber')
    expect(validateRule({ ...valid, waitLambda: 'abc' }).waitLambda).toBe('invalidNumber')
  })

  it('needs a whole number of waiting days', () => {
    expect(validateRule({ ...valid, waitMaxDays: '12.5' }).waitMaxDays).toBe('invalidInteger')
    expect(validateRule({ ...valid, waitMaxDays: '0' }).waitMaxDays).toBeUndefined()
  })

  it('rejects point tables that are not JSON', () => {
    expect(validateRule({ ...valid, pointTablesJson: '{oops' }).pointTablesJson).toBe('invalidJson')
  })

  it('reads Arabic-Indic digits and allows zero', () => {
    expect(parseDecimal('٤٠')).toBe(40)
    expect(parseDecimal('٠٫٥')).toBe(0.5)
    expect(parseDecimal('0')).toBe(0)
    expect(parseDecimal('')).toBeNull()
  })

  it('sends numbers and the JSON text under the brief\'s field names', () => {
    expect(ruleToBody({ ...valid, pointTablesJson: ' {"a":1} ' })).toEqual({
      financialWeight: 40, socialWeight: 30, healthWeight: 20, educationWeight: 10,
      povertyThreshold: 3500, waitLambda: 0.05, waitMaxDays: 180, pointTablesJson: '{"a":1}',
    })
  })

  it('round-trips an existing set into form values', () => {
    expect(ruleToValues({ ...base, pointTablesJson: '{"a":1}' })).toEqual({ ...valid, pointTablesJson: '{"a":1}' })
  })
})

describe('rule set actions by role', () => {
  it('lets the Auditor review a draft and nothing else', () => {
    expect(ruleActions('Auditor', base)).toEqual({ edit: false, review: true, approve: false, activate: false, approveWithoutReview: false })
    expect(ruleActions('Auditor', { ...base, status: 'Active' }).review).toBe(false)
  })

  it('lets the Manager edit and approve a draft but never review', () => {
    const actions = ruleActions('Manager', base)
    expect(actions.edit).toBe(true)
    expect(actions.approve).toBe(true)
    expect(actions.review).toBe(false)
    expect(actions.activate).toBe(false)
  })

  it('warns when approving before the Auditor approved, and hides approval after a rejection', () => {
    expect(ruleActions('Manager', base).approveWithoutReview).toBe(true)
    expect(ruleActions('Manager', { ...base, reviewOutcome: 'Approved' }).approveWithoutReview).toBe(false)
    expect(ruleActions('Manager', { ...base, reviewOutcome: 'Rejected' }).approve).toBe(false)
  })

  it('offers activation only once approved, and nothing once active', () => {
    expect(ruleActions('Manager', { ...base, status: 'Approved' })).toMatchObject({ edit: false, approve: false, activate: true })
    expect(ruleActions('Manager', { ...base, status: 'Active' })).toMatchObject({ edit: false, approve: false, activate: false })
  })
})
