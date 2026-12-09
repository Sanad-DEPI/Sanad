import { describe, expect, it } from 'vitest'
import { AppRoles } from '../types/roles'
import type { StaffAccount } from '../types/staffAdmin'
import { assignableStaffRoles, canActivate, canDeactivate, isOwnAccount, roleChangeOptions, validateStaffForm } from './staffAdmin'

const account = (over: Partial<StaffAccount> = {}): StaffAccount => ({
  id: 'u1', email: 'm@sanad.test', role: 'Manager', roles: ['Manager'], isActive: true, ...over,
})

describe('assignable staff roles', () => {
  it('never include public roles or SuperAdmin', () => {
    expect(assignableStaffRoles).not.toContain(AppRoles.Donor)
    expect(assignableStaffRoles).not.toContain(AppRoles.Beneficiary)
    expect(assignableStaffRoles).not.toContain(AppRoles.SuperAdmin)
    expect(assignableStaffRoles).toHaveLength(6)
  })

  it('offer every role except the current one for a role change', () => {
    const options = roleChangeOptions(account())
    expect(options).not.toContain('Manager')
    expect(options).toHaveLength(5)
  })
})

describe('validateStaffForm', () => {
  it('requires a valid email, a password and a staff role', () => {
    expect(validateStaffForm({ email: '', password: '', role: '' })).toEqual({ email: 'required', password: 'required', role: 'required' })
    expect(validateStaffForm({ email: 'nope', password: 'x', role: 'Manager' })).toEqual({ email: 'invalid' })
    expect(validateStaffForm({ email: 'a@b.co', password: 'x', role: 'Manager' })).toEqual({})
  })

  it('rejects roles outside the assignable list', () => {
    expect(validateStaffForm({ email: 'a@b.co', password: 'x', role: 'Donor' }).role).toBe('required')
    expect(validateStaffForm({ email: 'a@b.co', password: 'x', role: 'SuperAdmin' }).role).toBe('required')
  })
})

describe('account state helpers', () => {
  it('recognizes the signed-in account regardless of case', () => {
    expect(isOwnAccount(account({ email: 'Boss@Sanad.test' }), 'boss@sanad.test')).toBe(true)
    expect(isOwnAccount(account(), 'other@sanad.test')).toBe(false)
    expect(isOwnAccount(account({ email: null }), 'x')).toBe(false)
  })

  it('offers the right toggle, and both when the active flag is unknown', () => {
    expect([canDeactivate(account()), canActivate(account())]).toEqual([true, false])
    expect([canDeactivate(account({ isActive: false })), canActivate(account({ isActive: false }))]).toEqual([false, true])
    expect([canDeactivate(account({ isActive: null })), canActivate(account({ isActive: null }))]).toEqual([true, true])
  })
})
