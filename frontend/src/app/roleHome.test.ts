import { describe, expect, it } from 'vitest'
import { landingPathFor, onboardingPath, roleLanding } from './roleHome'
import { allRoles } from '../types/roles'

describe('landingPathFor', () => {
  it('has a landing route for every backend role', () => {
    for (const role of allRoles) expect(roleLanding[role]).toMatch(/^\//)
  })

  it('sends a Beneficiary without a family to onboarding', () => {
    expect(landingPathFor(['Beneficiary'], false)).toBe(onboardingPath)
    expect(landingPathFor(['Beneficiary'], true)).toBe('/beneficiary/cases')
  })

  it('routes staff roles to their queues', () => {
    expect(landingPathFor(['Treasurer'], null)).toBe('/payouts')
    expect(landingPathFor(['Auditor'], null)).toBe('/scoring-rules')
    expect(landingPathFor(['SuperAdmin'], null)).toBe('/admin/staff')
  })

  it('denies unknown roles', () => {
    expect(landingPathFor(['Mystery'], null)).toBe('/access-denied')
  })
})
