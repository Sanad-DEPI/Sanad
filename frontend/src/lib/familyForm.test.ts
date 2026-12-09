import { describe, expect, it } from 'vitest'
import { emptyHead, emptyMember, familyBody, validateHead, validateMember } from './familyForm'

describe('family form', () => {
  it('requires every head-of-family field', () => {
    expect(Object.keys(validateHead(emptyHead()))).toHaveLength(4)
    expect(validateHead({ headFullName: 'A', nationalId: '1', phoneNumber: '2', address: 'x' })).toEqual({})
  })

  it('requires member fields and rejects a future birth date', () => {
    expect(Object.keys(validateMember(emptyMember()))).toHaveLength(3)
    const now = Date.parse('2026-12-09')
    expect(validateMember({ fullName: 'B', relationship: 'Son', dateOfBirth: '2027-01-01' }, now).dateOfBirth).toBe('future')
    expect(validateMember({ fullName: 'B', relationship: 'Son', dateOfBirth: '2015-01-01' }, now)).toEqual({})
  })

  it('trims text and nests members in the request body', () => {
    const body = familyBody(
      { headFullName: ' Sara ', nationalId: ' 123 ', phoneNumber: '010', address: ' Cairo ' },
      [{ fullName: ' Omar ', relationship: 'Son', dateOfBirth: '2015-01-01' }],
    )
    expect(body.headFullName).toBe('Sara')
    expect(body.members).toEqual([{ fullName: 'Omar', relationship: 'Son', dateOfBirth: '2015-01-01' }])
  })
})
