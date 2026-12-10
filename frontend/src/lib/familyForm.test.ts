import { describe, expect, it } from 'vitest'
import { emptyHead, emptyMember, familyBody, validateHead, validateMember, validateOnboardingMembers } from './familyForm'

describe('family form', () => {
  it('requires every head-of-family field', () => {
    expect(Object.keys(validateHead(emptyHead()))).toHaveLength(4)
    expect(validateHead({ headFullName: 'A', phoneNumber: '2', address: 'x', governorate: 'Cairo' })).toEqual({})
  })

  it('requires member fields and rejects a future birth date', () => {
    expect(Object.keys(validateMember(emptyMember()))).toHaveLength(4)
    const now = Date.parse('2026-12-09T12:00:00Z')
    const minor = { ...emptyMember(), fullName: 'B', relationship: 'Son', dateOfBirth: '2015-01-01', gender: 'ذكر' }
    expect(validateMember({ ...minor, dateOfBirth: '2027-01-01' }, now).dateOfBirth).toBe('future')
    expect(validateMember(minor, now)).toEqual({})
    expect(validateMember({ ...minor, dateOfBirth: '2000-01-01' }, now).nationalId).toBe('adultIdRequired')
  })

  it('maps family and member values to the backend request contract', () => {
    const body = familyBody(
      { headFullName: ' Sara ', phoneNumber: '010', address: ' Cairo ', governorate: ' القاهرة ' },
      [{
        fullName: ' Sara ',
        nationalId: ' 29001010101010 ',
        relationship: '',
        dateOfBirth: '1990-01-01',
        gender: 'Female',
        isProvider: true,
        isHouseholdHead: true,
      }],
    )
    expect(body.headFullName).toBe('Sara')
    expect(body).toMatchObject({
      phone: '010',
      address: 'Cairo',
      governorate: 'القاهرة',
      members: [{
        fullName: 'Sara',
        nationalId: '29001010101010',
        birthDate: '1990-01-01',
        gender: 'أنثى',
        relation: 'رب الأسرة',
        isProvider: true,
        isHouseholdHead: true,
      }],
    })
    expect(body).not.toHaveProperty('phoneNumber')
    expect(body).not.toHaveProperty('nationalId')
    expect(body.members[0]).not.toHaveProperty('relationship')
    expect(body.members[0]).not.toHaveProperty('dateOfBirth')
  })

  it('requires one household-head member whose name matches the family profile', () => {
    const head = { ...emptyMember(), fullName: 'Sara Ali', isHouseholdHead: true }
    expect(validateOnboardingMembers('Sara Ali', [])).toBe('membersRequired')
    expect(validateOnboardingMembers('Sara Ali', [emptyMember()])).toBe('householdHeadRequired')
    expect(validateOnboardingMembers('Sara Ali', [head, { ...head, fullName: 'Sara Ali' }])).toBe('householdHeadRequired')
    expect(validateOnboardingMembers('Sara Ali', [{ ...head, fullName: 'Someone else' }])).toBe('householdHeadNameMismatch')
    expect(validateOnboardingMembers('Sara Ali', [head])).toBeNull()
  })
})
