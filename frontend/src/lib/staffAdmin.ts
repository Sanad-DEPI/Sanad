import { AppRoles, type AppRole } from '../types/roles'
import type { StaffAccount } from '../types/staffAdmin'

/**
 * Roles the Super Admin may assign. The swagger summary says "SuperAdmin and public roles cannot be
 * assigned", so Donor, Beneficiary and SuperAdmin are never offered. The backend stays authoritative.
 */
export const assignableStaffRoles: AppRole[] = [
  AppRoles.Manager,
  AppRoles.DocumentReviewer,
  AppRoles.FieldOfficer,
  AppRoles.PayoutAuditor,
  AppRoles.Treasurer,
  AppRoles.Auditor,
]

const emailPattern = /^[^\s@]+@[^\s@]+\.[^\s@]+$/

export interface StaffFormValues {
  email: string
  password: string
  role: string
}

export interface StaffFormErrors {
  email?: 'required' | 'invalid'
  password?: 'required'
  role?: 'required'
}

export function validateStaffForm(values: StaffFormValues): StaffFormErrors {
  const errors: StaffFormErrors = {}
  const email = values.email.trim()
  if (!email) errors.email = 'required'
  else if (!emailPattern.test(email)) errors.email = 'invalid'
  // Password rules are the server's; it returns its own message, shown as returned.
  if (!values.password) errors.password = 'required'
  if (!values.role || !assignableStaffRoles.includes(values.role as AppRole)) errors.role = 'required'
  return errors
}

/** Roles a member can be moved to: every assignable role except the current one. */
export const roleChangeOptions = (account: StaffAccount): AppRole[] =>
  assignableStaffRoles.filter((role) => role !== account.role)

/** The signed-in Super Admin's own row gets no actions, so they cannot lock themselves out. */
export const isOwnAccount = (account: StaffAccount, signedInEmail: string | undefined) =>
  Boolean(signedInEmail && account.email && account.email.toLowerCase() === signedInEmail.toLowerCase())

/** With no recognizable flag both actions stay available, so a wrong field guess never blocks the work. */
export const canDeactivate = (account: StaffAccount) => account.isActive !== false
export const canActivate = (account: StaffAccount) => account.isActive !== true
