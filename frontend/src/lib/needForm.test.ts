import { describe, expect, it } from 'vitest'
import { emptyNeed, validateNeed } from './needForm'

describe('validateNeed', () => {
  it('requires every field', () => {
    expect(validateNeed(emptyNeed())).toEqual({ description: 'required', category: 'required', estimatedPrice: 'required' })
  })

  it('rejects prices that are not a positive amount', () => {
    const base = { description: 'Wheelchair', category: 'Medical' }
    expect(validateNeed({ ...base, estimatedPrice: 'abc' }).estimatedPrice).toBe('invalidPrice')
    expect(validateNeed({ ...base, estimatedPrice: '0' }).estimatedPrice).toBe('invalidPrice')
    expect(validateNeed({ ...base, estimatedPrice: '-5' }).estimatedPrice).toBe('invalidPrice')
  })

  it('accepts a valid need, including Arabic-Indic digits', () => {
    expect(validateNeed({ description: 'Wheelchair', category: 'Medical', estimatedPrice: '4500' })).toEqual({})
    expect(validateNeed({ description: 'Wheelchair', category: 'Medical', estimatedPrice: '٤٥٠٠' })).toEqual({})
  })
})
